using nadena.dev.ndmf.animator;

namespace Inso.Optimization
{
    internal sealed class DeleteCombinerBypassStatesPass : AnimatorPass<DeleteCombinerBypassStatesPass>
    {
        private const string CombinerBypassName = "Combiner Bypass";

        protected override bool IsEnabled(AnimatorConfig config) => config.DeleteCombinerBypassStates;

        protected override void ProcessController(VirtualAnimatorController controller)
        {
            foreach (var stateMachine in GetStateMachines(controller))
            {
                ProcessStateMachine(stateMachine);
            }
        }

        private static void ProcessStateMachine(VirtualStateMachine stateMachine)
        {
            foreach (var child in stateMachine.StateMachines)
            {
                ProcessStateMachine(child.StateMachine);
            }

            RemoveStates(stateMachine, state => state.Name.Contains(CombinerBypassName));
        }
    }
}
