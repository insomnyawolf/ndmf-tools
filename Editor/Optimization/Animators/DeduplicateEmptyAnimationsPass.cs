using System.Linq;
using nadena.dev.ndmf.animator;
using UnityEditor;

namespace Inso.Optimization
{
    internal sealed class DeduplicateEmptyAnimationsPass : AnimatorPass<DeduplicateEmptyAnimationsPass>
    {
        private VirtualClip EmptyClip;

        protected override bool IsEnabled(AnimatorConfig config) => config.DeduplicateEmptyAnimations;

        protected override void Prepare(AnimatorServicesContext animatorServices)
        {
            EmptyClip = VirtualClip.Create("Empty");
            EmptyClip.Settings = new AnimationClipSettings { loopTime = false };
        }

        protected override void ProcessController(VirtualAnimatorController controller)
        {
            foreach (var state in controller.AllReachableNodes().OfType<VirtualState>())
            {
                ProcessState(state);
            }
        }

        private void ProcessState(VirtualState state)
        {
            if (state.Motion is VirtualBlendTree blendTree)
            {
                ProcessBlendTree(blendTree);
                return;
            }

            if (IsEmptyClip(state.Motion))
            {
                state.Motion = EmptyClip;
            }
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

            // NDMF doesn't notice changes inside a child, 
            // only when the list is assigned again
            if (isRefreshRequired)
            {
                blendTree.Children = blendTree.Children;
            }
        }

        private static bool IsEmptyClip(VirtualMotion motion)
        {
            return motion is VirtualClip clip && !clip.IsMarkerClip && !HasKeyframes(clip);
        }
    }
}
