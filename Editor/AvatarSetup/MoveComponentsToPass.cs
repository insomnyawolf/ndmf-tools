using Inso.Core;
using nadena.dev.ndmf;
using nadena.dev.ndmf.animator;
using UnityEditor;
using UnityEngine;

namespace Inso.AvatarSetup
{
    [DependsOnContext(typeof(AnimatorServicesContext))]
    internal sealed class MoveComponentsToPass : PassCore<MoveComponentsToPass>
    {
        protected override void Main(BuildContext context)
        {
            var pathRemapper = context.Extension<AnimatorServicesContext>().ObjectPathRemapper;

            foreach (var component in GetComponentsInChildren<MoveComponentsTo>())
            {
                ProcessOne(component, pathRemapper);
            }
        }

        private static void ProcessOne(MoveComponentsTo component, ObjectPathRemapper pathRemapper)
        {
            var mode = component.Mode;
            var origin = component.gameObject;
            var target = component.Target;

            if (target == null)
            {
                MissingTargetWarning.Report(component);
            }

            // It must not be moved with the others
            Object.DestroyImmediate(component);

            if (target == null) return;

            // This Update Animation Paths
            pathRemapper.ReplaceObject(origin, target.gameObject);

            foreach (var source in origin.GetComponents<Behaviour>())
            {
                MoveComponent(source, target.gameObject, mode);
            }
        }

        private static void MoveComponent(Behaviour source, GameObject targetObject, MoveComponentsMode mode)
        {
            var type = source.GetType();

            Component destination = null;

            if (mode == MoveComponentsMode.TryReplace)
            {
                destination = targetObject.GetComponent(type);
            }

            if (destination == null)
            {
                destination = targetObject.AddComponent(type);
            }

            EditorUtility.CopySerialized(source, destination);

            Object.DestroyImmediate(source);
        }
    }
}
