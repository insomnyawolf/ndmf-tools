using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Inso.AvatarCommon
{
    internal static class StateMachines
    {
        // Unity has no public property for this
        private const string NormalizedProperty = "m_NormalizedBlendValues";

        /// <summary>The machine itself first, then the ones inside of it.</summary>
        public static IEnumerable<AnimatorStateMachine> Machines(AnimatorStateMachine machine)
        {
            if (machine == null) yield break;

            yield return machine;

            foreach (var child in machine.stateMachines)
            {
                foreach (var nested in Machines(child.stateMachine))
                {
                    yield return nested;
                }
            }
        }

        /// <summary>A machine's own states first, then those of its child machines.</summary>
        public static IEnumerable<AnimatorState> States(AnimatorStateMachine machine)
        {
            return Machines(machine)
                .SelectMany(nested => nested.states)
                .Select(child => child.state)
                .Where(state => state != null);
        }

        public static IEnumerable<AnimatorTransitionBase> Transitions(AnimatorStateMachine machine)
        {
            // Broken controllers can have empty entries in these lists
            return Machines(machine)
                .SelectMany(OwnTransitions)
                .Where(transition => transition != null);
        }

        private static IEnumerable<AnimatorTransitionBase> OwnTransitions(AnimatorStateMachine machine)
        {
            foreach (var transition in machine.anyStateTransitions)
            {
                yield return transition;
            }

            foreach (var transition in machine.entryTransitions)
            {
                yield return transition;
            }

            foreach (var child in machine.states)
            {
                if (child.state == null) continue;

                foreach (var transition in child.state.transitions)
                {
                    yield return transition;
                }
            }

            foreach (var child in machine.stateMachines)
            {
                foreach (var transition in machine.GetStateMachineTransitions(child.stateMachine))
                {
                    yield return transition;
                }
            }
        }

        public static bool IsNormalized(BlendTree tree)
        {
            using var data = new SerializedObject(tree);

            return SerializedData.Find(data, NormalizedProperty).boolValue;
        }

        /// <summary>An always-on layer that plays one motion.</summary>
        public static AnimatorControllerLayer Layer(string name, string stateName, Motion motion)
        {
            var machine = new AnimatorStateMachine { name = name };
            var state = machine.AddState(stateName);

            state.motion = motion;
            state.writeDefaultValues = true;
            machine.defaultState = state;

            return new AnimatorControllerLayer
            {
                name = name,
                defaultWeight = 1,
                stateMachine = machine
            };
        }
    }
}
