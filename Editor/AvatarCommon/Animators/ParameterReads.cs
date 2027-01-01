using System.Collections.Generic;
using System.Linq;
using UnityEditor.Animations;
using VRC.SDK3.Avatars.Components;

namespace Inso.AvatarCommon
{
    internal static class ParameterReads
    {
        /// <summary>
        /// What transitions, state settings and parameter drivers on states read.
        /// </summary>
        public static HashSet<string> OutsideMotions(AnimatorController controller)
        {
            var parameters = new HashSet<string>();

            foreach (var layer in controller.layers)
            {
                foreach (var transition in StateMachines.Transitions(layer.stateMachine))
                {
                    parameters.UnionWith(transition.conditions.Select(condition => condition.parameter));
                }

                foreach (var state in StateMachines.States(layer.stateMachine))
                {
                    AddState(state, parameters);
                }
            }

            return parameters;
        }

        private static void AddState(AnimatorState state, HashSet<string> parameters)
        {
            if (state.timeParameterActive)
            {
                parameters.Add(state.timeParameter);
            }

            if (state.speedParameterActive)
            {
                parameters.Add(state.speedParameter);
            }

            if (state.cycleOffsetParameterActive)
            {
                parameters.Add(state.cycleOffsetParameter);
            }

            if (state.mirrorParameterActive)
            {
                parameters.Add(state.mirrorParameter);
            }

            foreach (var driver in state.behaviours.OfType<VRCAvatarParameterDriver>())
            {
                foreach (var parameter in driver.parameters)
                {
                    if (!string.IsNullOrEmpty(parameter.source))
                    {
                        parameters.Add(parameter.source);
                    }
                }
            }
        }
    }
}
