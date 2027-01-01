using System;
using System.Collections.Generic;
using System.Linq;
using Inso.Core;
using nadena.dev.ndmf;
using nadena.dev.ndmf.animator;

namespace Inso.Optimization
{
    /// <summary>
    /// Goes through every animator controller of the avatar, if its setting is enabled.
    /// </summary>
    [DependsOnContext(typeof(AnimatorServicesContext))]
    internal abstract class AnimatorPass<T> : PassCore<T> where T : PassCore<T>, new()
    {
        protected override void Main(BuildContext context)
        {
            if (!IsEnabled(context.GetState<BuildOptions>().Animator)) return;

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

        /// <summary>
        /// The state machine of each layer. Synced layers have none,
        /// they use the states of another layer.
        /// </summary>
        protected static IEnumerable<VirtualStateMachine> GetStateMachines(VirtualAnimatorController controller)
        {
            return controller.Layers
                .Select(layer => layer.StateMachine)
                .Where(stateMachine => stateMachine != null);
        }

        protected static void RemoveStates(VirtualStateMachine stateMachine, Predicate<VirtualState> shouldRemove)
        {
            var states = stateMachine.States;

            var remainingStates = states.RemoveAll(child => shouldRemove(child.State));

            if (remainingStates.Count != states.Count)
            {
                stateMachine.States = remainingStates;
            }
        }

        protected static IEnumerable<VirtualClip> GetEditableClips(VirtualAnimatorController controller)
        {
            // Marker clips can't be modified
            return controller.AllReachableNodes()
                .OfType<VirtualClip>()
                .Where(clip => !clip.IsMarkerClip);
        }

        protected static bool HasKeyframes(VirtualClip clip)
        {
            return GetKeyframeCounts(clip).Any(count => count > 0);
        }

        protected static IEnumerable<int> GetKeyframeCounts(VirtualClip clip)
        {
            foreach (var binding in clip.GetFloatCurveBindings())
            {
                var curve = clip.GetFloatCurve(binding);

                if (curve != null)
                {
                    yield return curve.length;
                }
            }

            foreach (var binding in clip.GetObjectCurveBindings())
            {
                var keyframes = clip.GetObjectCurve(binding);

                if (keyframes != null)
                {
                    yield return keyframes.Length;
                }
            }
        }
    }
}
