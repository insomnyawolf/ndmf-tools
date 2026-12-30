using nadena.dev.ndmf.animator;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;

public class DeleteUselessBindings : AllControllersPassAbstract<DeleteUselessBindings>
{
    private Dictionary<string, string> VirtualToRealPath;

    protected override bool IsEnabled(AnimatorConfig config) => config.DeleteUselessBindings;

    protected override void Prepare(AnimatorServicesContext animatorServices)
    {
        VirtualToRealPath = animatorServices.ObjectPathRemapper.GetVirtualToRealPathMap();
    }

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

    private void ProcessClip(VirtualClip clip)
    {
        // Shortcut as you can't modify those
        if (clip.IsMarkerClip) return;

        var uselessPaths = clip.GetFloatCurveBindings()
            .Concat(clip.GetObjectCurveBindings())
            .Where(binding => !DoesBindingDoSomething(binding))
            .Select(binding => binding.path)
            .ToHashSet();

        if (uselessPaths.Count == 0) return;

        // A null path deletes the binding
        clip.EditPaths(path => uselessPaths.Contains(path) ? null : path);
    }

    private bool DoesBindingDoSomething(EditorCurveBinding binding)
    {
        if (!VirtualToRealPath.TryGetValue(binding.path, out var realPath)) return false;

        if (realPath == null) return false;

        binding.path = realPath;

        return AnimationUtility.GetAnimatedObject(BuildContext.AvatarRootObject, binding) != null;
    }
}
