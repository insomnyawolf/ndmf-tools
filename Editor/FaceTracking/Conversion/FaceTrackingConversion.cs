using System.Collections.Generic;
using System.Linq;
using Inso.AvatarCommon;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Works out how to replace an old VRCFaceTracking setup (parameters and animator)
    /// with native tracking.
    /// Nothing on the avatar is changed here.
    /// </summary>
    internal static class FaceTrackingConversion
    {
        internal const string LogPrefix = "[Face Tracking to VRChat Native] ";

        /// <summary>
        /// scan: a recent scan of the same avatar, to avoid reading every animator again.
        /// </summary>
        public static ConversionResult Analyse(VRCAvatarDescriptor avatar, FaceTrackingToVRChatNative settings, AnimatorScan scan = null)
        {
            scan ??= new AnimatorScan(avatar);

            var result = new ConversionResult();
            var inputs = SetupDetection.ChooseInputs(scan, settings);
            var converted = SetupDetection.Converted(scan, inputs);

            FindMappings(avatar, scan, inputs, result);

            var keptLayers = FindKeptLayers(avatar, scan, converted, result);

            OldSetupRemoval.Plan(avatar, scan, converted, result, keptLayers);
            result.Mods = VrcftModSupport.Analyse(scan, converted, KeptInputs(scan, keptLayers));
            result.HasEyeRotation = converted.Any(asset => SetupDetection.IsEyeRotation(scan.Probe(asset)));

            result.Warnings.AddRange(result.Mods.Warnings);
            ConversionWarnings.CheckDuplicates(scan, converted, result);
            ConversionWarnings.CheckOtherNativeTracking(avatar, result);
            ConversionWarnings.CheckInputs(avatar, inputs, result);

            if (settings.useAllShapes)
            {
                ConversionWarnings.CheckNameList(result);
                new NativeDetail(result).Apply();
            }

            ConversionWarnings.CheckLimitedShapes(settings, result);
            ConversionWarnings.CheckSharedShapes(avatar, result);

            return result;
        }

        private static void FindMappings(VRCAvatarDescriptor avatar, AnimatorScan scan, List<ConversionInput> inputs, ConversionResult result)
        {
            var mappings = new Dictionary<(string Key, string Shape), ShapeMapping>();
            var sources = new HashSet<string>();

            foreach (var input in inputs)
            {
                var probe = scan.Probe(input.Asset);

                if (probe.UsedSources.Count == 0)
                {
                    result.Warnings.Add($"{input.Asset.name}: no VRCFT parameters found in its blend trees.");
                    continue;
                }

                sources.UnionWith(probe.UsedSources);
                new ShapeMapper(avatar, input, probe, mappings, result).Run();
            }

            result.SourceCount = sources.Count;
            result.Mappings.AddRange(MappingOrder.Sort(mappings.Values));

            ConversionWarnings.CheckMeshCount(result);
        }

        /// <summary>
        /// For each converted controller, a new one with the layers that native tracking
        /// does not replace.
        /// </summary>
        private static Dictionary<Object, AnimatorController> FindKeptLayers(VRCAvatarDescriptor avatar, AnimatorScan scan,
            ICollection<Object> converted, ConversionResult result)
        {
            var kept = new Dictionary<Object, AnimatorController>();

            foreach (var controller in scan.Controllers)
            {
                if (!converted.Contains(controller.Asset) || AvatarSearch.IsLeftOut(controller.Owner)) continue;

                result.Unconverted.TryGetValue(controller.Asset, out var unconverted);

                var layers = KeptLayers.Extract(avatar, controller, unconverted);

                if (layers != null)
                {
                    kept[controller.Asset] = layers;
                }
                else if (unconverted != null)
                {
                    ConversionWarnings.AddLostOutputs(controller, unconverted, result);
                }
            }

            return kept;
        }

        private static List<ConversionInput> KeptInputs(AnimatorScan scan, Dictionary<Object, AnimatorController> keptLayers)
        {
            var inputs = new List<ConversionInput>();

            foreach (var controller in scan.Controllers)
            {
                if (!keptLayers.TryGetValue(controller.Asset, out var layers)) continue;

                inputs.Add(new ConversionInput
                {
                    Asset = layers,
                    Owner = controller.Owner,
                    PathRoot = controller.PathRoot
                });
            }

            return inputs;
        }
    }
}
