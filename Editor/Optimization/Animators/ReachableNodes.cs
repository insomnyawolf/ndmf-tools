using System.Collections.Generic;
using nadena.dev.ndmf.animator;

namespace Inso.Optimization
{
    /// <summary>
    /// What a layer can get to from its entry and any state transitions,
    /// through all of its state machines.
    /// It ignores the conditions, so it only leaves out what can never play.
    /// </summary>
    internal sealed class ReachableNodes
    {
        private readonly HashSet<VirtualState> States = new();
        private readonly HashSet<VirtualStateMachine> StateMachines = new();

        private readonly Dictionary<VirtualState, VirtualStateMachine> OwnerOfState = new();
        private readonly Dictionary<VirtualStateMachine, VirtualStateMachine> ParentOfStateMachine = new();

        private readonly Queue<VirtualState> PendingStates = new();

        public ReachableNodes(VirtualStateMachine root)
        {
            ReadStructure(root, parent: null);

            AddStateMachine(root);
            AddAnyStateTransitions();

            while (PendingStates.Count > 0)
            {
                var state = PendingStates.Dequeue();

                AddDestinations(state.Transitions);
            }
        }

        public bool Contains(VirtualState state) => States.Contains(state);

        public bool Contains(VirtualStateMachine stateMachine) => StateMachines.Contains(stateMachine);

        private void ReadStructure(VirtualStateMachine stateMachine, VirtualStateMachine parent)
        {
            if (!ParentOfStateMachine.TryAdd(stateMachine, parent)) return;

            foreach (var child in stateMachine.States)
            {
                if (child.State != null)
                {
                    OwnerOfState[child.State] = stateMachine;
                }
            }

            foreach (var child in stateMachine.StateMachines)
            {
                ReadStructure(child.StateMachine, stateMachine);
            }
        }

        /// <summary>
        /// They work from everywhere in the layer, even when nothing leads to their state machine.
        /// </summary>
        private void AddAnyStateTransitions()
        {
            foreach (var stateMachine in ParentOfStateMachine.Keys)
            {
                if (stateMachine.AnyStateTransitions.Count == 0) continue;

                AddStateMachine(stateMachine);
                AddDestinations(stateMachine.AnyStateTransitions);
            }
        }

        private void AddState(VirtualState state)
        {
            if (state == null) return;

            if (!States.Add(state)) return;

            PendingStates.Enqueue(state);

            // A transition can go directly to a state inside of another state machine
            if (OwnerOfState.TryGetValue(state, out var owner))
            {
                AddStateMachine(owner);
            }
        }

        private void AddStateMachine(VirtualStateMachine stateMachine)
        {
            if (stateMachine == null) return;

            if (!StateMachines.Add(stateMachine)) return;

            AddState(stateMachine.DefaultState);
            AddDestinations(stateMachine.EntryTransitions);
            AddExits(stateMachine);
        }

        /// <summary>
        /// Leaving a state machine continues in its parent,
        /// with the transitions that start at the state machine.
        /// </summary>
        private void AddExits(VirtualStateMachine stateMachine)
        {
            if (!ParentOfStateMachine.TryGetValue(stateMachine, out var parent)) return;

            if (parent == null) return;

            AddStateMachine(parent);

            if (parent.StateMachineTransitions.TryGetValue(stateMachine, out var transitions))
            {
                AddDestinations(transitions);
            }
        }

        private void AddDestinations(IEnumerable<VirtualTransitionBase> transitions)
        {
            foreach (var transition in transitions)
            {
                AddState(transition.DestinationState);
                AddStateMachine(transition.DestinationStateMachine);
            }
        }
    }
}
