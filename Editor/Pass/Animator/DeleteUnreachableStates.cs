using nadena.dev.ndmf.animator;
using System.Collections.Generic;

public class DeleteUnreachableStates : AllControllersPassAbstract<DeleteUnreachableStates>
{
    private readonly HashSet<VirtualStateMachine> ProcessedStateMachines = new();

    protected override bool IsEnabled(AnimatorConfig config) => config.DeleteUnreachableStates;

    protected override void ProcessController(VirtualAnimatorController controller)
    {
        foreach (var layer in controller.Layers)
        {
            ProcessedStateMachines.Clear();

            ProcessStateMachine(layer.StateMachine);
        }
    }

    private void ProcessStateMachine(VirtualStateMachine stateMachine)
    {
        if (!ProcessedStateMachines.Add(stateMachine)) return;

        var reachableStates = new HashSet<VirtualState>();

        AddReachableStates(stateMachine.DefaultState, reachableStates);
        AddReachableStates(stateMachine.EntryTransitions, reachableStates);
        AddReachableStates(stateMachine.AnyStateTransitions, reachableStates);

        var states = stateMachine.States;
        var remainingStates = states.RemoveAll(child => !reachableStates.Contains(child.State));

        if (remainingStates.Count != states.Count) stateMachine.States = remainingStates;
    }

    private void AddReachableStates(IEnumerable<VirtualTransitionBase> transitions, HashSet<VirtualState> reachableStates)
    {
        foreach (var transition in transitions)
        {
            var destinationStateMachine = transition.DestinationStateMachine;

            if (destinationStateMachine != null) ProcessStateMachine(destinationStateMachine);

            AddReachableStates(transition.DestinationState, reachableStates);
        }
    }

    private void AddReachableStates(VirtualState state, HashSet<VirtualState> reachableStates)
    {
        if (state == null) return;

        if (!reachableStates.Add(state)) return;

        AddReachableStates(state.Transitions, reachableStates);
    }
}
