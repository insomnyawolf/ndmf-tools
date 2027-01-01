using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Inso.AvatarCommon;
using nadena.dev.modular_avatar.core;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Decides for every component that uses an old animator what has to go and what stays.
    /// </summary>
    internal sealed class RemovalPlanner
    {
        // Finds the innermost list entry in a property path
        private static readonly Regex ListEntryPath = new(@"^(.*)\.Array\.data\[(\d+)\]");

        private readonly VRCAvatarDescriptor Avatar;
        private readonly AnimatorScan Scan;
        private readonly ICollection<Object> Converted;
        private readonly ConversionResult Result;
        private readonly RemovalSteps Steps;

        // For some of the converted animators, the layers that stay
        private readonly IReadOnlyDictionary<Object, AnimatorController> Kept;

        // Menu toggles of mods that share a name with a tracking input
        private readonly HashSet<string> Toggles = new();

        public RemovalPlanner(VRCAvatarDescriptor avatar, AnimatorScan scan, ICollection<Object> converted,
            ConversionResult result, IReadOnlyDictionary<Object, AnimatorController> kept)
        {
            Avatar = avatar;
            Scan = scan;
            Converted = converted;
            Result = result;
            Steps = result.Removal;
            Kept = kept;
        }

        public void Run()
        {
            CollectNeededParameters();
            CollectAvatarParameters();
            CollectOldParameters();

            foreach (var uses in Scan.References.GroupBy(reference => reference.Component))
            {
                PlanComponent(uses.Key, uses.ToList());
            }

            PlanSyncedParameters();
        }

        /// <summary>Notes what the animators that stay in the build use.</summary>
        private void CollectNeededParameters()
        {
            var staying = Scan.Staying(Converted)
                .Select(controller => controller.Asset)
                .Concat(Kept.Values);

            foreach (var animator in staying)
            {
                var probe = Scan.Probe(animator);

                Toggles.UnionWith(probe.Toggles);

                // Tracking values come from native tracking now, so nothing has to declare them
                var needed = probe.Parameters.Where(name => !VrcftSources.IsTracking(name) || probe.Toggles.Contains(name));

                Steps.Rules.Needed.UnionWith(needed);
            }
        }

        /// <summary>
        /// An old animator on the avatar itself can't be removed, so what it uses stays too.
        /// </summary>
        private void CollectAvatarParameters()
        {
            foreach (var reference in Scan.References)
            {
                if (!(reference.Component is VRCAvatarDescriptor) || !Converted.Contains(reference.Asset)) continue;

                Steps.Rules.Needed.UnionWith(Scan.Probe(reference.Asset).Parameters);
            }
        }

        private void CollectOldParameters()
        {
            foreach (var animator in Converted)
            {
                Steps.Rules.Old.UnionWith(Scan.Probe(animator).Parameters);
            }

            foreach (var home in Scan.References.GroupBy(reference => reference.Component.gameObject))
            {
                var isOnlyOld = home.All(reference => Converted.Contains(reference.Asset));

                if (home.Key != Avatar.gameObject && isOnlyOld)
                {
                    Steps.Homes.Add(home.Key);
                }
            }
        }

        private void PlanComponent(MonoBehaviour component, List<AnimatorReference> uses)
        {
            var old = uses.Where(use => Converted.Contains(use.Asset)).ToList();

            if (old.Count == 0 || AvatarSearch.IsLeftOut(component)) return;

            var names = string.Join(", ", old.Select(use => use.Asset.name).Distinct());

            if (component is VRCAvatarDescriptor)
            {
                Result.Warnings.Add($"{names} is one of the avatar's own animators, so it was not removed. "
                    + "Take the old face tracking layers out of it, or both systems will move the face.");
                return;
            }

            if (old.Count < uses.Count)
            {
                Steps.SharedTrims.Add(component);
            }

            var swapped = old.Where(use => Kept.ContainsKey(use.Asset)).ToList();
            var removed = old.Except(swapped).ToList();

            PlanSwaps(component, swapped, isOnlyOld: old.Count == uses.Count);

            if (removed.Count > 0)
            {
                PlanRemoval(component, removed, names, isOnlyRemoved: removed.Count == uses.Count);
            }
        }

        /// <param name="isOnlyRemoved">whether all animators of the component go.</param>
        private void PlanRemoval(MonoBehaviour component, List<AnimatorReference> removed, string names, bool isOnlyRemoved)
        {
            // The same component can also hold the menu or parameters of a mod
            var isShared = isOnlyRemoved && ComponentTrimming.HoldsNeeded(component, Steps.Rules.Needed);

            if (isOnlyRemoved && !isShared)
            {
                PlanWholeComponent(component, removed, names);
                return;
            }

            if (isShared)
            {
                Steps.Trims.Add(component);
            }

            foreach (var use in removed)
            {
                PlanEntry(use, isShared);
            }
        }

        private void PlanSwaps(MonoBehaviour component, List<AnimatorReference> swapped, bool isOnlyOld)
        {
            foreach (var use in swapped)
            {
                var kept = Kept[use.Asset];
                var layers = string.Join(", ", kept.layers.Select(layer => layer.name));

                Steps.Swaps.Add(new RemovalSteps.Swap { Component = component, Path = use.Path, Kept = kept });
                Steps.Notes.Add($"{use.Asset.name} (on {component.name}), except these layers: {layers}");
            }

            if (swapped.Count > 0 && isOnlyOld)
            {
                Steps.Trims.Add(component);
            }
        }

        private void PlanWholeComponent(MonoBehaviour component, List<AnimatorReference> removed, string names)
        {
            var features = VrcFuryComponents.FeaturesToRemove(component, removed.Select(use => use.Path));

            if (features == null)
            {
                Steps.Components.Add(component);
                Steps.Notes.Add($"{names} (on {component.name})");
                return;
            }

            foreach (var feature in features)
            {
                Steps.Entries.Add(new RemovalSteps.ListEntry(component, VrcFuryComponents.FeatureList, feature));
            }

            Steps.Notes.Add($"{names} (on {component.name}, its other VRCFury features are kept)");
        }

        /// <summary>Removes one animator from a component that stays.</summary>
        private void PlanEntry(AnimatorReference use, bool isShared)
        {
            var name = use.Asset.name;
            var place = use.Component.name;
            var entry = ListEntryPath.Match(use.Path);

            if (!entry.Success)
            {
                Result.Warnings.Add($"{name} on '{place}' could not be removed automatically. "
                    + "Take it off that component, or both systems will move the face.");
                return;
            }

            var list = entry.Groups[1].Value;
            var index = int.Parse(entry.Groups[2].Value);
            var keptPart = isShared ? "menus and parameters that mods use" : "the other animators there";

            Steps.Entries.Add(new RemovalSteps.ListEntry(use.Component, list, index));
            Steps.Notes.Add($"{name} (on {place}, {keptPart} are kept)");
        }

        /// <summary>
        /// Synced copies of the old parameters would waste sync memory and fight with
        /// the native values.
        /// </summary>
        private void PlanSyncedParameters()
        {
            foreach (var list in AvatarSearch.ComponentsInBuild<ModularAvatarParameters>(Avatar.gameObject))
            {
                var count = 0;

                foreach (var parameter in list.parameters)
                {
                    if (!IsOldSynced(parameter)) continue;

                    Steps.Parameters.Add(new RemovalSteps.OldParameter { List = list, Name = parameter.nameOrPrefix });
                    count++;
                }

                if (count > 0)
                {
                    Steps.Notes.Add($"{count} old tracking parameters (on {list.name})");
                }
            }
        }

        private bool IsOldSynced(ParameterConfig parameter)
        {
            if (!ParameterCleanupRules.IsPlain(parameter) || parameter.syncType == ParameterSyncType.NotSynced) return false;

            var name = parameter.nameOrPrefix;
            var isOldTracking = Steps.Rules.Old.Contains(name) && VrcftSources.IsTracking(name);

            return (isOldTracking || VrcftSources.IsTemplateTracking(name)) && !Toggles.Contains(name);
        }
    }
}
