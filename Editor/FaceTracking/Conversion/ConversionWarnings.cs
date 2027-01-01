using System.Collections.Generic;
using System.Linq;
using Inso.AvatarCommon;
using nadena.dev.modular_avatar.core;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    internal static class ConversionWarnings
    {
        /// <summary>The most meshes that VRChat supports for face tracking.</summary>
        public const int MaxMeshes = 16;

        public static void CheckInputs(VRCAvatarDescriptor avatar, ICollection<ConversionInput> inputs, ConversionResult result)
        {
            if (inputs.Count > 0) return;

            result.Warnings.Add(NothingFound(avatar));
        }

        public static string NothingFound(VRCAvatarDescriptor avatar)
        {
            return $"No old VRCFT face tracking was found on '{avatar.name}', so there is nothing to convert. "
                + "If it has one, add its animator controller to Extra Controllers.";
        }

        /// <param name="parent">the object that is tagged EditorOnly.</param>
        public static string LeftOut(FaceTrackingToVRChatNative settings, Transform parent)
        {
            return $"'{parent.name}' is tagged EditorOnly, so the converter on '{settings.name}' is left out of the build and does nothing. "
                + $"Move '{settings.name}' out of it, for example directly under the avatar.";
        }

        /// <summary>
        /// The names come from an internal part of the SDK, so an update can move them.
        /// </summary>
        public static void CheckNameList(ConversionResult result)
        {
            if (ShapeNames.HasOtherNames) return;

            result.Warnings.Add("The list of SRanipal, ARKit and FACS shape names was not found in this version of the VRChat SDK. "
                + "Only shapes named like VRChat's own keys can be added for full detail.");
        }

        public static void CheckMeshCount(ConversionResult result)
        {
            if (result.Meshes.Count <= MaxMeshes) return;

            var skipped = string.Join(", ", result.Meshes.Skip(MaxMeshes).Select(mesh => mesh.name));

            result.Warnings.Add($"{result.Meshes.Count} meshes found, but VRChat supports {MaxMeshes}. These will not move: {skipped}.");
        }

        public static void AddLostOutputs(ConversionInput input, IEnumerable<AnimatorOutput> outputs, ConversionResult result)
        {
            var lost = string.Join(", ", outputs.Select(output => $"{output.Path}: {output.Property}"));

            result.Warnings.Add($"{input.Asset.name} also moves {lost}, which native tracking can't do. "
                + "Only animator controllers can be kept in part, so that is lost.");
        }

        /// <summary>
        /// The same animator twice is easy to end up with while moving a setup from VRCFury
        /// to Modular Avatar.
        /// </summary>
        public static void CheckDuplicates(AnimatorScan scan, ICollection<Object> converted, ConversionResult result)
        {
            var relevant = scan.References.Where(reference =>
                (converted.Contains(reference.Asset) || result.Mods.Triggered.Contains(reference.Asset))
                && !AvatarSearch.IsLeftOut(reference.Component));

            foreach (var uses in relevant.GroupBy(reference => reference.Asset))
            {
                var components = uses.Select(use => use.Component).Distinct().ToList();

                if (components.Count < 2) continue;

                var places = string.Join(", ", components.Select(Describe));

                result.Warnings.Add($"{uses.Key.name} is on the avatar more than once: {places}. "
                    + "Remove the one you don't need, or its layers and menus are added twice.");
            }
        }

        private static string Describe(MonoBehaviour component)
        {
            var type = VrcFuryComponents.IsVrcFury(component) ? "VRCFury" : component.GetType().Name;

            return $"{type} on '{component.name}'";
        }

        public static void CheckOtherNativeTracking(VRCAvatarDescriptor avatar, ConversionResult result)
        {
            foreach (var other in AvatarSearch.ComponentsInBuild<ModularAvatarNativeFT>(avatar.gameObject))
            {
                if (!other.enabled) continue;

                result.Warnings.Add($"'{other.name}' already has a Modular Avatar Native Facial Tracking component. "
                    + "Remove it, or the build can fail or move shapes twice. This converter adds its own.");
            }
        }

        /// <summary>
        /// VRChat stops custom expressions at 100%, while plain mappings can go further.
        /// </summary>
        public static void CheckLimitedShapes(FaceTrackingToVRChatNative settings, ConversionResult result)
        {
            var limited = result.Mappings
                .Where(mapping => mapping.IsEnabled && mapping.Multiplier > 1 && NativeFaceTracking.NeedsExpression(mapping, settings.eyeLookStrength))
                .Select(mapping => mapping.Shape)
                .Distinct()
                .ToList();

            if (limited.Count == 0) return;

            result.Warnings.Add($"{string.Join(", ", limited)} should move past 100%, but VRChat stops shapes that follow a curve at 100%.");
        }

        /// <summary>
        /// VRChat does not say which one wins when an animator and native tracking
        /// move the same shape.
        /// </summary>
        public static void CheckSharedShapes(VRCAvatarDescriptor avatar, ConversionResult result)
        {
            var nativeShapes = new HashSet<string>(result.Mappings.Where(mapping => mapping.IsEnabled).Select(mapping => mapping.Shape));

            foreach (var mod in result.Mods.Animators)
            {
                var shared = SetupDetection.TrackedShapes(mod.Probe)
                    .Where(output => result.Meshes.Contains(AvatarSearch.FindRenderer(avatar, mod.Input.PathRoot, output.Path)))
                    .Select(output => output.ShapeName)
                    .Where(nativeShapes.Contains)
                    .Distinct()
                    .ToList();

                if (shared.Count == 0) continue;

                result.Warnings.Add($"The mod {mod.Input.Asset.name} and native tracking both move {string.Join(", ", shared)}. "
                    + "If it looks wrong in game, change the mod so it does not move them.");
            }
        }
    }
}
