using nadena.dev.ndmf.animator;

public class DeduplicateEmptyAnimations : AllControllersPassAbstract<DeduplicateEmptyAnimations>
{
    private VirtualClip EmptyClip;

    protected override bool IsEnabled(AnimatorConfig config) => config.DeduplicateEmptyAnimations;

    protected override void Prepare(AnimatorServicesContext animatorServices)
    {
        EmptyClip = AnimationCache.CreateEmptyClip();
    }

    protected override void ProcessController(VirtualAnimatorController controller)
    {
        foreach (var node in controller.AllReachableNodes())
        {
            if (node is VirtualState state)
            {
                ProcessState(state);
            }
        }
    }

    private void ProcessState(VirtualState state)
    {
        if (state.Motion is VirtualBlendTree blendTree)
        {
            ProcessBlendTree(blendTree);
            return;
        }

        if (IsEmptyClip(state.Motion)) state.Motion = EmptyClip;
    }

    private void ProcessBlendTree(VirtualBlendTree blendTree)
    {
        var isRefreshRequired = false;

        foreach (var child in blendTree.Children)
        {
            if (child.Motion is VirtualBlendTree childTree)
            {
                ProcessBlendTree(childTree);
                continue;
            }

            if (!IsEmptyClip(child.Motion)) continue;

            child.Motion = EmptyClip;
            isRefreshRequired = true;
        }

        // Will not save otherwise i believe
        if (isRefreshRequired) blendTree.Children = blendTree.Children;
    }

    private static bool IsEmptyClip(VirtualMotion motion)
    {
        return motion is VirtualClip clip && !clip.IsMarkerClip && !HasKeyframes(clip);
    }
}
