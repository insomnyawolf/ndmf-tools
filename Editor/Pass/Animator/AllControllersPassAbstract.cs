using nadena.dev.ndmf;
using nadena.dev.ndmf.animator;
using System.Collections.Generic;
using System.Linq;

/// <summary>Goes through every animator controller of the avatar, if its setting is enabled.</summary>
[DependsOnContext(typeof(AnimatorServicesContext))]
public abstract class AllControllersPassAbstract<T> : PassCore<T> where T : PassCore<T>, new()
{
    protected override void Main(BuildContext context)
    {
        if (!IsEnabled(InsoExtension.AnimatorConfig)) return;

        var animatorServices = context.Extension<AnimatorServicesContext>();

        Prepare(animatorServices);

        var allControllers = animatorServices.ControllerContext.GetAllControllers();

        foreach (var controller in allControllers)
        {
            ProcessController(controller);
        }
    }

    protected abstract bool IsEnabled(AnimatorConfig config);

    /// <summary>Runs once, before the first controller.</summary>
    protected virtual void Prepare(AnimatorServicesContext animatorServices) { }

    protected abstract void ProcessController(VirtualAnimatorController controller);

    protected static bool HasKeyframes(VirtualClip clip)
    {
        return GetKeyframeCounts(clip).Any(count => count > 0);
    }

    protected static IEnumerable<int> GetKeyframeCounts(VirtualClip clip)
    {
        foreach (var binding in clip.GetFloatCurveBindings())
        {
            var curve = clip.GetFloatCurve(binding);

            if (curve != null) yield return curve.length;
        }

        foreach (var binding in clip.GetObjectCurveBindings())
        {
            var keyframes = clip.GetObjectCurve(binding);

            if (keyframes != null) yield return keyframes.Length;
        }
    }
}
