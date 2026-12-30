using System;
using UnityEngine;
using UnnamedUiToolkit;

[DisallowMultipleComponent]
[InsoHeader("Inso Config", Description = "Optimizes the avatar when it is built")]
public class InsoConfig : InsoComponentBase
{
    [Button]
    [Tooltip("Turns on the safe options and turns off the rest.")]
    public void UseRecommended()
    {
        AnimatorConfig.SetSafeOptions(true);
        AnimatorConfig.SetOtherOptions(false);
    }

    [EnableIf(nameof(IsAnythingEnabled))]
    [Button]
    public void TurnEverythingOff()
    {
        AnimatorConfig.SetSafeOptions(false);
        AnimatorConfig.SetOtherOptions(false);
    }

    [DisplayName("Animator")]
    [field: SerializeField]
    public AnimatorConfig AnimatorConfig { get; set; }

    // Nothing reads these options yet
    [Hide]
    [field: SerializeField]
    public PluginConfig PluginConfig { get; set; }

    private bool IsAnythingEnabled()
    {
        return AnimatorConfig.IsAnythingEnabled;
    }
}

// The labels are only for the inspector. Renaming a property would lose the values saved on the avatars
[Serializable]
public class AnimatorConfig
{
    [Title("Safe")]
    [DisplayName("Stop looping one-frame animations")]
    [field: Tooltip("Turns off Loop Time on animations that never change, because looping them does nothing.")]
    [field: SerializeField]
    public bool ForceNoLoopOneFrameAnimation { get; set; }

    [DisplayName("Merge empty animations")]
    [field: Tooltip("Replaces every animation without keyframes with the same empty one.")]
    [field: SerializeField]
    public bool DeduplicateEmptyAnimations { get; set; }

    [Title("Check your avatar after using these")]
    [DisplayName("Remove unreachable states")]
    [field: Tooltip("Removes states that no transition leads to. In layers with sub state machines it can also remove states that are used.")]
    [field: SerializeField]
    public bool DeleteUnreachableStates { get; set; }

    [DisplayName("Remove bindings to missing objects")]
    [field: Tooltip("Removes animated properties whose object or component doesn't exist. If an animation has a broken property on an object, its working ones on that object are removed too.")]
    [field: SerializeField]
    public bool DeleteUselessBindings { get; set; }

    [DisplayName("Remove empty layers")]
    [field: Tooltip("Removes layers without keyframes, state behaviours or an avatar mask. The first layer always stays.")]
    [field: SerializeField]
    public bool ClearEmptyLayersAgressive { get; set; }

    [DisplayName("Remove \"Combiner Bypass\" states")]
    [field: Tooltip("Removes every state with \"Combiner Bypass\" in its name.")]
    [field: SerializeField]
    public bool DeleteCombinerBypassStates { get; set; }

    public bool IsAnythingEnabled =>
        ForceNoLoopOneFrameAnimation
        || DeduplicateEmptyAnimations
        || DeleteUnreachableStates
        || DeleteUselessBindings
        || ClearEmptyLayersAgressive
        || DeleteCombinerBypassStates;

    public void SetSafeOptions(bool isEnabled)
    {
        ForceNoLoopOneFrameAnimation = isEnabled;
        DeduplicateEmptyAnimations = isEnabled;
    }

    public void SetOtherOptions(bool isEnabled)
    {
        DeleteUnreachableStates = isEnabled;
        DeleteUselessBindings = isEnabled;
        ClearEmptyLayersAgressive = isEnabled;
        DeleteCombinerBypassStates = isEnabled;
    }
}

[Serializable]
public class PluginConfig
{
    [field: SerializeField]
    public bool DetailedReport { get; set; }
    [field: SerializeField]
    public bool AditionalConsoleLogging { get; set; }
}
