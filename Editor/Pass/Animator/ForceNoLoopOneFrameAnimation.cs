using nadena.dev.ndmf.animator;
using System.Linq;

public class ForceNoLoopOneFrameAnimation : AllControllersPassAbstract<ForceNoLoopOneFrameAnimation>
{
    protected override bool IsEnabled(AnimatorConfig config) => config.ForceNoLoopOneFrameAnimation;

    protected override void ProcessController(VirtualAnimatorController controller)
    {
        foreach (var node in controller.AllReachableNodes())
        {
            if (node is VirtualClip clip)
            {
                ProcessClip(clip);
            }
        }
    }

    private static void ProcessClip(VirtualClip clip)
    {
        // Shortcut as you can't modify those
        if (clip.IsMarkerClip) return;

        var settings = clip.Settings;

        if (!settings.loopTime) return;

        var hasLongCurves = GetKeyframeCounts(clip).Any(count => count > 1);

        if (hasLongCurves) return;

        settings.loopTime = false;
        clip.Settings = settings;
    }
}
