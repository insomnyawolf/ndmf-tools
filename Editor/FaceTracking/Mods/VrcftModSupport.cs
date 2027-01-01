using System.Collections.Generic;
using System.Linq;
using Inso.AvatarCommon;
using nadena.dev.modular_avatar.core;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Keeps animator mods written for VRCFT working: gives the old parameters they read values
    /// from native tracking.
    /// </summary>
    internal static class VrcftModSupport
    {
        private const string HeadTrackingFolder = "v2/Head/";

        /// <param name="converted">
        /// the animators that native tracking replaces.
        /// kept: the layers of them that stay.
        /// </param>
        public static ModPlan Analyse(AnimatorScan scan, ICollection<Object> converted, ICollection<ConversionInput> kept = null)
        {
            var plan = new ModPlan { References = scan.References };
            var read = new HashSet<string>();
            var written = new HashSet<string>();

            foreach (var controller in scan.Staying(converted))
            {
                if (!AddAnimator(plan, scan, controller, read, written)) continue;

                plan.Mods.Add($"{controller.Asset.name} (on {controller.Owner.name})");
                plan.Triggered.Add(controller.Asset);
            }

            foreach (var layers in kept ?? new ConversionInput[0])
            {
                AddAnimator(plan, scan, layers, read, written);
            }

            // A parameter that a mod animates itself, e.g. its own smoothing,
            // must be left to the mod
            PlanParameters(plan, read.Where(parameter => !written.Contains(parameter)));

            return plan;
        }

        private static void PlanParameters(ModPlan plan, IEnumerable<string> parameters)
        {
            foreach (var parameter in parameters)
            {
                if (VrcftSources.SwitchFor(parameter) is { } builtIn)
                {
                    plan.Switches[parameter] = builtIn;
                }
                else
                {
                    plan.Forwards[parameter] = VrcftSources.Match(parameter).Expression;
                }
            }
        }

        /// <summary>
        /// Collects the tracking parameters that an animator reads and writes.
        /// Returns whether it uses face tracking at all.
        /// </summary>
        private static bool AddAnimator(ModPlan plan, AnimatorScan scan, ConversionInput input, HashSet<string> read, HashSet<string> written)
        {
            var name = input.Asset.name;
            var probe = scan.Probe(input.Asset);
            var values = probe.ReadParameters.Where(parameter => ReadsWholeValue(probe, parameter)).ToList();
            var binary = probe.ReadParameters.Where(IsOnlyBinary).ToList();

            if (probe.ReadParameters.Any(parameter => parameter.Contains(HeadTrackingFolder)))
            {
                plan.Warnings.Add($"{name} reads VRCFT head tracking (v2/Head). VRChat has no native version of it, so that part will not move.");
            }

            if (values.Count == 0 && binary.Count == 0) return false;

            plan.Animators.Add(new ModAnimator { Input = input, Probe = probe });
            read.UnionWith(values);
            written.UnionWith(probe.Outputs.Where(output => output.IsParameter).Select(output => output.Property));

            if (binary.Count > 0)
            {
                plan.Warnings.Add($"{name} also reads binary parameters such as {binary[0]}. Those are not filled in, so other players may not see that part of the mod.");
            }

            return true;
        }

        private static bool ReadsWholeValue(AnimatorProbe probe, string parameter)
        {
            if (VrcftSources.SwitchFor(parameter) != null) return true;

            return VrcftSources.Match(parameter) != null && !probe.Toggles.Contains(parameter);
        }

        private static bool IsOnlyBinary(string parameter) =>
            VrcftSources.Match(parameter) == null && VrcftSources.MatchBinary(parameter, out _, out _);

        /// <summary>Only call this on the build copy.</summary>
        public static void Apply(ModPlan plan, VRCAvatarDescriptor avatar, ModularAvatarNativeFT nativeTracking, float sensitivity)
        {
            EaseTriggers(plan, sensitivity);

            foreach (var forward in plan.Forwards)
            {
                nativeTracking.ParameterBehaviors.Add(new ModularAvatarNativeFT.ParameterBehavior
                {
                    Target = ModularAvatarNativeFT.BehaviorTarget.ForwardToAnimator,
                    AnimatorParameter = forward.Key,
                    Combine = ModularAvatarNativeFT.BehaviorCombine.Custom,
                    Expression = forward.Value
                });
            }

            if (plan.Switches.Count > 0)
            {
                TrackingSwitches.Add(avatar, plan.Switches);
            }
        }

        /// <summary>Swaps mods for copies that are easier to trigger.</summary>
        private static void EaseTriggers(ModPlan plan, float sensitivity)
        {
            var easedCopies = new Dictionary<Object, AnimatorController>();

            foreach (var reference in plan.References)
            {
                if (!plan.Triggered.Contains(reference.Asset) || !(reference.Asset is AnimatorController mod)) continue;

                if (!easedCopies.TryGetValue(mod, out var copy))
                {
                    copy = ModTriggers.Ease(mod, sensitivity, plan.TriggerNotes);
                    easedCopies[mod] = copy;
                }

                if (copy != null)
                {
                    SerializedData.SetReference(reference.Component, reference.Path, copy);
                }
            }
        }
    }
}
