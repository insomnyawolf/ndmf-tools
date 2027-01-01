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
        [Group("Fine tuning", Tooltip = "Optional, it works without changing anything here.")]
        [DisplayName("Eye Movement Range")]
        [Tooltip("How far the eyes can turn with the eye bones, in degrees, when the Avatar Descriptor allows less. Eyes that only partly follow their bones are compensated for. Also applies to the simulated look without eye tracking. 0 keeps the eye bones still and only uses blendshapes.")]
        [Range(0, 60)] public float eyeTurnRange = 30;

        [DisplayName("Eye Shape Strength")]
        [Tooltip("How strongly the look blendshapes follow your eyes. 1 matches the old animator. Higher reaches the full look sooner.")]
        [Range(0.5f, 4)] public float eyeLookStrength = 1;

        [DisplayName("Emote / Mod Sensitivity")]
        [Tooltip("How easily mods that switch on at a certain expression, such as emotes, trigger. 1 is the tuned default, 2 needs half as much of the expression. Does not change your face or how often a mod is blocked.")]
        [Range(0.5f, 3)] public float modSensitivity = 1;

        [DisplayName("Use All Face Shapes")]
        [Tooltip("Moves every face shape that the avatar has and VRChat can track, also the ones that the old animator left out or merged, such as separate left and right sides. Off copies the old animator as it is. Turn it off if shapes clip or move too much.")]
        public bool useAllShapes;

        [Group("Only if something was not detected")]
        [DisplayName("Extra Controllers")]
        [Tooltip("Usually empty. Old face tracking is detected at every build. Add an animator controller or blend tree here only when it was not detected, so it is converted too. Mods do not belong here, they are kept by themselves.")]
        public List<Object> controllers = new();
    }
}
