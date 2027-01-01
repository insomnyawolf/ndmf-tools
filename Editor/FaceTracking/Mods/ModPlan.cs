using System.Collections.Generic;
using UnityEngine;

namespace Inso.FaceTracking
{
    /// <summary>An animator that stays in the build and reads face tracking.</summary>
    internal sealed class ModAnimator
    {
        public ConversionInput Input;
        public AnimatorProbe Probe;
    }

    internal sealed class ModPlan
    {
        /// <summary>Names for the Inspector and the report.</summary>
        public readonly List<string> Mods = new();

        public readonly List<ModAnimator> Animators = new();

        /// <summary>Old parameter name to native expression.</summary>
        public readonly SortedDictionary<string, string> Forwards = new();

        /// <summary>Old "tracking active" parameter to VRChat's built-in one.</summary>
        public readonly SortedDictionary<string, string> Switches = new();

        /// <summary>Where the avatar uses each controller.</summary>
        public IReadOnlyList<AnimatorReference> References;

        /// <summary>Mods whose triggers may be made easier.</summary>
        public readonly HashSet<Object> Triggered = new();

        public readonly List<string> TriggerNotes = new();
        public readonly List<string> Warnings = new();
    }
}
