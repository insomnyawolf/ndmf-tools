using System.Linq;
using nadena.dev.ndmf.animator;

namespace Inso.Optimization
{
    internal sealed class DeleteUnreachableStatesPass : AnimatorPass<DeleteUnreachableStatesPass>
    {
        protected override bool IsEnabled(AnimatorConfig config) => config.DeleteUnreachableStates;

        protected override void ProcessController(VirtualAnimatorController controller)
        {
            foreach (var stateMachine in GetStateMachines(controller))
            {
                var reachableNodes = new ReachableNodes(stateMachine);

                RemoveUnreachable(stateMachine, reachableNodes);
            }
        }

        private static void RemoveUnreachable(VirtualStateMachine stateMachine, ReachableNodes reachableNodes)
        {
            RemoveStates(stateMachine, state => !reachableNodes.Contains(state));

            RemoveStateMachines(stateMachine, reachableNodes);

            foreach (var child in stateMachine.StateMachines)
            {
                RemoveUnreachable(child.StateMachine, reachableNodes);
            }
        }

        private static void RemoveStateMachines(VirtualStateMachine stateMachine, ReachableNodes reachableNodes)
        {
            var stateMachines = stateMachine.StateMachines;
            var remainingStateMachines = stateMachines.RemoveAll(child => !reachableNodes.Contains(child.StateMachine));

            if (remainingStateMachines.Count == stateMachines.Count) return;

            stateMachine.StateMachines = remainingStateMachines;

            // The transitions that start at a state machine are stored in its parent
            var transitions = stateMachine.StateMachineTransitions;
            var unreachableSources = transitions.Keys.Where(source => !reachableNodes.Contains(source));

            stateMachine.StateMachineTransitions = transitions.RemoveRange(unreachableSources);
        }
    }
}
