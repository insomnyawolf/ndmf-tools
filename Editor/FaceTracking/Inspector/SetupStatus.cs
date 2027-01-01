using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    /// <summary>What the Inspector says about an avatar before anything is previewed.</summary>
    internal sealed class SetupStatus
    {
        private readonly VRCAvatarDescriptor Avatar;

        // The Extra Controllers list that this was made for
        private readonly List<Object> ExtraControllers;

        /// <summary>The old setups that will be converted.</summary>
        public readonly List<string> Setups;

        public readonly List<string> Mods;

        /// <summary>Extra controllers that may have been added by mistake.</summary>
        public readonly List<string> PossibleMods;

        public SetupStatus(VRCAvatarDescriptor avatar, AnimatorScan scan, FaceTrackingToVRChatNative settings)
        {
            var inputs = SetupDetection.ChooseInputs(scan, settings);
            var converted = SetupDetection.Converted(scan, inputs);

            Avatar = avatar;
            ExtraControllers = ReadExtraControllers(settings);

            Setups = inputs.Select(input => input.Asset.name).ToList();
            Mods = VrcftModSupport.Analyse(scan, converted).Mods;
            PossibleMods = ExtraControllers
                .Where(controller => SetupDetection.LooksLikeMod(scan.Probe(controller)))
                .Select(controller => controller.name)
                .ToList();
        }

        /// <summary>Whether it is still about this avatar and the current settings.</summary>
        public bool IsFor(VRCAvatarDescriptor avatar, FaceTrackingToVRChatNative settings) =>
            Avatar == avatar && ExtraControllers.SequenceEqual(ReadExtraControllers(settings));

        private static List<Object> ReadExtraControllers(FaceTrackingToVRChatNative settings) =>
            settings.controllers.Where(controller => controller != null).Distinct().ToList();
    }
}
