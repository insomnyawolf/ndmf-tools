using nadena.dev.ndmf.animator;

public class DeleteCombinerBypassStates : AllControllersPassAbstract<DeleteCombinerBypassStates>
{
    private const string CombinerBypassName = "Combiner Bypass";

    protected override bool IsEnabled(AnimatorConfig config) => config.DeleteCombinerBypassStates;

    protected override void ProcessController(VirtualAnimatorController controller)
    {
        foreach (var layer in controller.Layers)
        {
            ProcessStateMachine(layer.StateMachine);
        }
    }

    private static void ProcessStateMachine(VirtualStateMachine stateMachine)
    {
        foreach (var child in stateMachine.StateMachines)
        {
            ProcessStateMachine(child.StateMachine);
        }

        var states = stateMachine.States;
        var remainingStates = states.RemoveAll(child => child.State.Name.Contains(CombinerBypassName));

        if (remainingStates.Count != states.Count) stateMachine.States = remainingStates;
    }
}
