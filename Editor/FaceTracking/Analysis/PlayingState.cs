using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Animations;

namespace Inso.FaceTracking
{
    /// <summary>Finds the state that a layer ends up in when its parameters don't change.</summary>
    internal static class PlayingState
    {
        /// <returns>null when it never settles, or when the layer has no states.</returns>
        public static AnimatorState Find(AnimatorStateMachine machine, Func<string, float> valueOf)
        {
            if (machine == null) return null;

            var seen = new HashSet<AnimatorState>();
            var state = Enter(machine, valueOf);

            while (state != null && seen.Add(state))
            {
                var transition = machine.anyStateTransitions
                    .Where(candidate => candidate.destinationState != state)
                    .Concat(state.transitions)
                    .FirstOrDefault(candidate => IsTaken(candidate, valueOf));

                if (transition == null) return state;

                state = Follow(transition, machine, valueOf);
            }

            return null;
        }

        private static AnimatorState Enter(AnimatorStateMachine machine, Func<string, float> valueOf)
        {
            var entry = machine.entryTransitions.FirstOrDefault(transition => IsTaken(transition, valueOf));

            return entry != null ? Follow(entry, machine, valueOf) : machine.defaultState;
        }

        /// <param name="machine">where an exit starts again.</param>
        private static AnimatorState Follow(AnimatorTransitionBase transition, AnimatorStateMachine machine, Func<string, float> valueOf)
        {
            if (transition.isExit) return machine.defaultState;
            if (transition.destinationState != null) return transition.destinationState;

            var inner = transition.destinationStateMachine;

            return inner != null ? inner.defaultState : null;
        }

        private static bool IsTaken(AnimatorTransitionBase transition, Func<string, float> valueOf)
        {
            return !transition.mute && transition.conditions.All(condition => IsMet(condition, valueOf(condition.parameter)));
        }

        private static bool IsMet(AnimatorCondition condition, float value)
        {
            return condition.mode switch
            {
                AnimatorConditionMode.If => value != 0,
                AnimatorConditionMode.IfNot => value == 0,
                AnimatorConditionMode.Greater => value > condition.threshold,
                AnimatorConditionMode.Less => value < condition.threshold,
                AnimatorConditionMode.Equals => value == condition.threshold,
                AnimatorConditionMode.NotEqual => value != condition.threshold,
                _ => throw new ArgumentOutOfRangeException(nameof(condition), condition.mode, "Unknown condition"),
            };
        }
    }
}
