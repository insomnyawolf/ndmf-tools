using System.Collections.Generic;
using nadena.dev.ndmf.animator;
using UnityEditor;
using UnityEngine;

namespace Inso.Optimization
{
    internal sealed class DeleteUselessBindingsPass : AnimatorPass<DeleteUselessBindingsPass>
    {
        private const string AvatarRootPath = "";

        private Dictionary<string, string> VirtualToRealPath;

        protected override bool IsEnabled(AnimatorConfig config) => config.DeleteUselessBindings;

        protected override void Prepare(AnimatorServicesContext animatorServices)
        {
            VirtualToRealPath = animatorServices.ObjectPathRemapper.GetVirtualToRealPathMap();
        }

        protected override void ProcessController(VirtualAnimatorController controller)
        {
            foreach (var clip in GetEditableClips(controller))
            {
                ProcessClip(clip);
            }
        }

        private void ProcessClip(VirtualClip clip)
        {
            foreach (var binding in clip.GetFloatCurveBindings())
            {
                if (!DoesBindingDoSomething(binding))
                {
                    clip.SetFloatCurve(binding, null);
                }
            }

            foreach (var binding in clip.GetObjectCurveBindings())
            {
                if (!DoesBindingDoSomething(binding))
                {
                    clip.SetObjectCurve(binding, null);
                }
            }
        }

        private bool DoesBindingDoSomething(EditorCurveBinding binding)
        {
            // The component doesn't exist in the project anymore,
            // and NDMF can't remove these one by one
            if (binding.type == null) return true;

            if (binding.path == AvatarRootPath) return DoesRootBindingDoSomething(binding);

            if (!VirtualToRealPath.TryGetValue(binding.path, out var realPath)) return false;

            if (realPath == null) return false;

            binding.path = realPath;

            return DoesTargetExist(binding);
        }

        /// <summary>The root is not in the list of paths, because it never moves.</summary>
        private bool DoesRootBindingDoSomething(EditorCurveBinding binding)
        {
            // These change animator parameters or muscles, not a component
            if (binding.type == typeof(Animator)) return true;

            return DoesTargetExist(binding);
        }

        private bool DoesTargetExist(EditorCurveBinding binding)
        {
            return AnimationUtility.GetAnimatedObject(BuildContext.AvatarRootObject, binding) != null;
        }
    }
}
