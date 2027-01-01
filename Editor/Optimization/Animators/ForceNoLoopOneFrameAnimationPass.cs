using System.Linq;
using nadena.dev.ndmf.animator;

namespace Inso.Optimization
{
    internal sealed class ForceNoLoopOneFrameAnimationPass : AnimatorPass<ForceNoLoopOneFrameAnimationPass>
    {
        protected override bool IsEnabled(AnimatorConfig config) => config.ForceNoLoopOneFrameAnimation;

        protected override void ProcessController(VirtualAnimatorController controller)
        {
            foreach (var clip in GetEditableClips(controller))
            {
                ProcessClip(clip);
            }
        }

        private static void ProcessClip(VirtualClip clip)
        {
            var settings = clip.Settings;

            if (!settings.loopTime) return;

            var hasLongCurves = GetKeyframeCounts(clip).Any(count => count > 1);

            if (hasLongCurves) return;

            settings.loopTime = false;

            // NDMF keeps the additive pose in its own property and refuses it here,
            // but still returns it after a save
            settings.additiveReferencePoseClip = null;

            clip.Settings = settings;
        }
    }
}
