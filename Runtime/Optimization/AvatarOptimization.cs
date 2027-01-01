using System;
using Inso.Core;
using UnityEngine;
using UnnamedUiToolkit;

namespace Inso.Optimization
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Inso Tools/Avatar Optimization")]
    [InsoHeader("Avatar Optimization", Description = "Optimizes the avatar when it is built")]
    [InsoExperimental]
    public class AvatarOptimization : InsoComponentBase
    {
        [Button]
        [Tooltip("Turns on the safe options and turns off the rest.")]
        public void UseRecommended()
        {
            SetOptions(areSafeOnesEnabled: true);
        }

        [EnableIf(nameof(IsAnythingEnabled))]
        [Button]
        public void TurnEverythingOff()
        {
            SetOptions(areSafeOnesEnabled: false);
        }

        [DisplayName("Animator")]
        [field: SerializeField]
        public AnimatorConfig AnimatorConfig { get; set; } = new();

        [DisplayName("Synced parameters")]
        [field: Tooltip("An avatar can sync up to 256 bits. Smaller parameters leave room for more.")]
        [field: SerializeField]
        public ParameterReductionConfig ParameterConfig { get; set; } = new();

        /// <summary>The aggressive options are always turned off.</summary>
        private void SetOptions(bool areSafeOnesEnabled)
        {
            AnimatorConfig.SetOptions(areSafeOnesEnabled);
            ParameterConfig.SetOptions(areSafeOnesEnabled);
        }

        private bool IsAnythingEnabled()
        {
            return AnimatorConfig.IsAnythingEnabled || ParameterConfig.IsAnythingEnabled;
        }
    }

    // The labels are only for the inspector.
    // Renaming a property would lose the values saved on the avatars
    [Serializable]
    public class AnimatorConfig
    {
        [SafeOptions]
        [DisplayName("Stop looping one-frame animations")]
        [field: Tooltip("Turns off Loop Time on animations that never change, because looping them does nothing.")]
        [field: SerializeField]
        public bool ForceNoLoopOneFrameAnimation { get; set; }

        [DisplayName("Merge empty animations")]
        [field: Tooltip("Replaces every animation without keyframes with the same empty one.")]
        [field: SerializeField]
        public bool DeduplicateEmptyAnimations { get; set; }

        [DisplayName("Remove unreachable states")]
        [field: Tooltip("Removes states and sub state machines that no transition leads to.")]
        [field: SerializeField]
        public bool DeleteUnreachableStates { get; set; }

        [AggressiveOptions]
        [DisplayName("Remove bindings to missing objects")]
        [field: Tooltip("Removes animated properties whose object or component doesn't exist. Animations that use a missing object only to last longer become shorter.")]
        [field: SerializeField]
        public bool DeleteUselessBindings { get; set; }

        [DisplayName("Remove empty layers")]
        [field: Tooltip("Removes layers without keyframes, state behaviours or an avatar mask. The first layer always stays.")]
        [field: SerializeField]
        public bool ClearEmptyLayers { get; set; }

        [DisplayName("Remove \"Combiner Bypass\" states")]
        [field: Tooltip("Removes every state with \"Combiner Bypass\" in its name.")]
        [field: SerializeField]
        public bool DeleteCombinerBypassStates { get; set; }

        public bool IsAnythingEnabled =>
            ForceNoLoopOneFrameAnimation
            || DeduplicateEmptyAnimations
            || DeleteUnreachableStates
            || DeleteUselessBindings
            || ClearEmptyLayers
            || DeleteCombinerBypassStates;

        /// <summary>The aggressive options are always turned off.</summary>
        public void SetOptions(bool areSafeOnesEnabled)
        {
            ForceNoLoopOneFrameAnimation = areSafeOnesEnabled;
            DeduplicateEmptyAnimations = areSafeOnesEnabled;
            DeleteUnreachableStates = areSafeOnesEnabled;

            DeleteUselessBindings = false;
            ClearEmptyLayers = false;
            DeleteCombinerBypassStates = false;
        }
    }

    /// <summary>
    /// Makes the synced parameters smaller.
    /// The Console lists what was reduced, and why the rest was not.
    /// </summary>
    [Serializable]
    public class ParameterReductionConfig
    {
        [SafeOptions]
        [DisplayName("Remove wasted bits")]
        [Description("Stops syncing parameters that no animator reads, and gives whole numbers only the bits they need.")]
        [field: SerializeField]
        public bool IsLosslessEnabled { get; set; }

        [DisplayName("Shrink decimal values")]
        [Description("Decimals that don't need negative values use 7 bits instead of 8, which nobody should notice. The ones that are only ever 0 or 1 use a single bit, so other players see them switch without a fade.")]
        [field: SerializeField]
        public bool IsImperceptibleEnabled { get; set; }

        [AggressiveOptions]
        [DisplayName("Stop syncing PhysBones")]
        [Description("Every player's game calculates these values by itself, so they don't need to be sent. Players whose version of the avatar lacks the PhysBone, such as on Quest, no longer get them.")]
        [field: SerializeField]
        public bool IsPhysBoneSyncDisabled { get; set; }

        [DisplayName("Stop syncing contacts")]
        [Description("The same for contacts, but only for values that nothing else sets and that other players can calculate. Contacts marked as Local Only stay synced.")]
        [field: SerializeField]
        public bool IsContactSyncDisabled { get; set; }

        public bool IsAnythingEnabled =>
            IsLosslessEnabled
            || IsImperceptibleEnabled
            || IsPhysBoneSyncDisabled
            || IsContactSyncDisabled;

        /// <summary>The aggressive options are always turned off.</summary>
        public void SetOptions(bool areSafeOnesEnabled)
        {
            IsLosslessEnabled = areSafeOnesEnabled;
            IsImperceptibleEnabled = areSafeOnesEnabled;

            IsPhysBoneSyncDisabled = false;
            IsContactSyncDisabled = false;
        }
    }
}
