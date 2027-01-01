using System;
using System.Collections.Generic;
using System.Linq;
using Inso.AvatarCommon;
using VRC.SDK3.Avatars.Components;
using Object = UnityEngine.Object;

namespace Inso.FaceTracking
{
    internal static class SetupDetection
    {
        // A full face tracking setup reads at least this many inputs.
        // Smaller controllers are treated as mods
        private const int MainSetupInputs = 10;
        private const int MainSetupShapes = 8;

        // How Unity names the muscles that turn the eyes
        private static readonly string[] EyeMusclePrefixes = { "Left Eye ", "Right Eye " };

        private static HashSet<string> FaceShapeNames;

        /// <summary>The converter that a build uses.</summary>
        public static FaceTrackingToVRChatNative ActiveConverter(VRCAvatarDescriptor avatar)
        {
            return AvatarSearch.ComponentsInBuild<FaceTrackingToVRChatNative>(avatar.gameObject)
                .OrderByDescending(converter => converter.enabled)
                .FirstOrDefault();
        }

        /// <summary>
        /// Old face tracking setups on the avatar, without the mods that build on them.
        /// </summary>
        public static List<ConversionInput> FindInputs(AnimatorScan scan)
        {
            var found = scan.Controllers.Where(input => IsMainSetup(scan.Probe(input.Asset))).ToList();
            var live = found.Where(input => !AvatarSearch.IsLeftOut(input.Owner)).ToList();

            // A setup under an EditorOnly object can still be converted,
            // unless it is only parked next to the one in use
            return live.Count > 0 ? live : found;
        }

        /// <summary>
        /// The controllers to convert: what is found on the avatar,
        /// and the extra ones on the component's list.
        /// </summary>
        public static List<ConversionInput> ChooseInputs(AnimatorScan scan, FaceTrackingToVRChatNative settings)
        {
            var inputs = FindInputs(scan);

            foreach (var controller in settings.controllers)
            {
                if (controller == null || inputs.Any(input => input.Asset == controller)) continue;

                var onAvatar = scan.Controllers.FirstOrDefault(input => input.Asset == controller);

                inputs.Add(onAvatar ?? new ConversionInput
                {
                    Asset = controller,
                    Owner = settings.transform,
                    PathRoot = settings.transform
                });
            }

            return inputs;
        }

        /// <summary>
        /// What native tracking takes over: the inputs, and old eye rotation
        /// anywhere on the avatar.
        /// </summary>
        public static HashSet<Object> Converted(AnimatorScan scan, IEnumerable<ConversionInput> inputs)
        {
            var converted = new HashSet<Object>(inputs.Select(input => input.Asset));

            foreach (var controller in scan.Controllers)
            {
                if (IsEyeRotation(scan.Probe(controller.Asset)))
                {
                    converted.Add(controller.Asset);
                }
            }

            return converted;
        }

        public static bool LooksLikeMod(AnimatorProbe probe) => !IsMainSetup(probe) && !IsEyeRotation(probe);

        /// <summary>
        /// A main setup reads many tracking inputs and moves many standard face shapes.
        /// Anything else that reads tracking is a mod, even when it moves blendshapes,
        /// e.g. glasses that follow the nose or hair that follows a cheek puff.
        /// </summary>
        public static bool IsMainSetup(AnimatorProbe probe)
        {
            if (probe.UsedSources.Count < MainSetupInputs) return false;

            FaceShapeNames ??= ReadFaceShapeNames();

            var movedFaceShapes = TrackedShapes(probe)
                .Select(output => ShapeNames.Clean(output.ShapeName))
                .Where(FaceShapeNames.Contains)
                .Distinct();

            return movedFaceShapes.Count() >= MainSetupShapes;
        }

        private static HashSet<string> ReadFaceShapeNames()
        {
            var names = new HashSet<string>();

            foreach (var key in VrcftSources.NativeKeys)
            {
                names.Add(ShapeNames.Clean(key.ToString()));
                names.UnionWith(ShapeNames.OtherNames(key).Select(ShapeNames.Clean));
            }

            return names;
        }

        /// <summary>
        /// The old add-on that turned the eye bones. Native eye tracking replaces it.
        /// </summary>
        public static bool IsEyeRotation(AnimatorProbe probe)
        {
            var hasEyeMovement = false;

            foreach (var output in probe.TrackedOutputs)
            {
                var isEyeMuscle = EyeMusclePrefixes.Any(prefix => output.Property.StartsWith(prefix, StringComparison.Ordinal));

                // Other parameters are only used for calculations
                if (output.IsParameter && !isEyeMuscle) continue;
                if (!output.IsParameter) return false;

                hasEyeMovement = true;
            }

            return hasEyeMovement && probe.UsedSources.All(ReadsOnlyEyes);
        }

        private static bool ReadsOnlyEyes(string source)
        {
            return VrcftSources.All[source].Directions
                .SelectMany(direction => direction.Keys)
                .All(key => key.StartsWith(VrcftSources.EyeKeys, StringComparison.Ordinal));
        }

        public static IEnumerable<AnimatorOutput> TrackedShapes(AnimatorProbe probe) =>
            probe.TrackedOutputs.Where(output => output.IsBlendshape);
    }
}
