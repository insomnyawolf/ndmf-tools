using System.Collections.Generic;
using Inso.Core;
using UnityEngine;
using UnnamedUiToolkit;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Converts an old VRCFaceTracking animator into MA Native Facial Tracking while
    /// the avatar is built.
    /// </summary>
    [AddComponentMenu("Inso Tools/Face Tracking to VRChat Native")]
    [DisallowMultipleComponent]
    [InsoHeader("Face Tracking to VRChat Native", Description = "Replaces VRCFaceTracking (VRCFT) animators with VRChat's built-in face tracking when the avatar is built")]
    [InsoExperimental]
    [ConversionPreview]
    public sealed class FaceTrackingToVRChatNative : InsoComponentBase
    {
        private const float Least = 0.5f;
        private const float Most = 2;

        [Group("Fine tuning", Tooltip = "Optional, it works without changing anything here. 100% is normal.")]
        [DisplayName("Eye Movement")]
        [Tooltip("How far the eye bones turn. 200% turns them twice as far. Above 100% the irises can disappear behind the lids. Eyes that the look blendshapes move too never turn less than the Avatar Descriptor allows. Also applies to the simulated look without eye tracking.")]
        [Percentage(Least, Most)] public float eyeMovement = 1;

        [DisplayName("Eye Shape Strength")]
        [Tooltip("How strongly the look blendshapes follow your eyes. 100% matches the old animator. Higher reaches the full look sooner.")]
        [Percentage(Least, Most)] public float eyeLookStrength = 1;

        [DisplayName("Emote / Mod Sensitivity")]
        [Tooltip("How easily mods that switch on at a certain expression, such as emotes, trigger. 200% needs half as much of the expression. Does not change your face or how often a mod is blocked.")]
        [Percentage(Least, Most)] public float modSensitivity = 1;

        [DisplayName("Use All Face Shapes")]
        [Tooltip("Moves every face shape that the avatar has and VRChat can track, also the ones that the old animator left out or merged, such as separate left and right sides. Off copies the old animator as it is. Turn it off if shapes clip or move too much.")]
        public bool useAllShapes;

        [Group("Only if something was not detected")]
        [DisplayName("Extra Controllers")]
        [Tooltip("Usually empty. Old face tracking is detected at every build. Add an animator controller or blend tree here only when it was not detected, so it is converted too. Mods do not belong here, they are kept by themselves.")]
        public List<Object> controllers = new();
    }
}
