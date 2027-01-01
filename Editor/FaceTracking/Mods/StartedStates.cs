using System.Collections.Generic;
using System.Linq;
using Inso.AvatarCommon;
using UnityEditor.Animations;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Finds out which expressions led to each state of a layer,
    /// so the way out can be matched with the way in.
    /// </summary>
    internal sealed class StartedStates
    {
        private readonly AnimatorState Rest;
        private readonly Dictionary<AnimatorState, HashSet<string>> ParametersByState = new();
        private readonly Dictionary<AnimatorTransitionBase, AnimatorState> Origins = new();
        private readonly List<string> AllParameters;

        public StartedStates(AnimatorStateMachine machine)
        {
            Rest = machine.defaultState;

            foreach (var transition in StateMachines.Transitions(machine))
            {
                AddStart(transition, StartingParameters(transition));
            }

            CollectOrigins(machine);
            FollowUnconditionalTransitions();

            AllParameters = ParametersByState.Values.SelectMany(parameters => parameters).Distinct().ToList();
        }

        /// <summary>Whether a transition goes back to rest.</summary>
        public bool Ends(AnimatorTransitionBase transition) =>
            transition.isExit || transition.destinationState == Rest;

        /// <summary>
        /// Whether the expression has to move away from neutral for this condition.
        /// </summary>
        public static bool Starts(AnimatorCondition condition, TrackingSource source)
        {
            var away = condition.threshold > source.Neutral ? AnimatorConditionMode.Greater : AnimatorConditionMode.Less;

            return condition.mode == away;
        }

        /// <summary>The expressions that a transition can end.</summary>
        public ICollection<string> StartedBefore(AnimatorTransitionBase transition)
        {
            if (!Origins.TryGetValue(transition, out var state))
            {
                // Any State can end whatever the layer started, unless it starts something itself
                var isStarting = StartingParameters(transition).Count > 0;

                return isStarting ? new List<string>() : AllParameters;
            }

            if (ParametersByState.TryGetValue(state, out var parameters)) return parameters;

            return new List<string>();
        }

        private void CollectOrigins(AnimatorStateMachine machine)
        {
            foreach (var state in StateMachines.States(machine))
            {
                foreach (var transition in state.transitions)
                {
                    if (transition != null)
                    {
                        Origins.Add(transition, state);
                    }
                }
            }
        }

        private static List<string> StartingParameters(AnimatorTransitionBase transition)
        {
            var parameters = new List<string>();

            foreach (var condition in transition.conditions)
            {
                var source = VrcftSources.Match(condition.parameter);

                if (source != null && Starts(condition, source))
                {
                    parameters.Add(condition.parameter);
                }
            }

            return parameters;
        }

        /// <summary>
        /// What follows without a condition, e.g. after a fade in,
        /// was started by the same expression.
        /// </summary>
        private void FollowUnconditionalTransitions()
        {
            var unconditional = Origins.Where(origin => origin.Key.conditions.Length == 0).ToList();
            bool hasFoundMore;

            do
            {
                hasFoundMore = false;

                foreach (var origin in unconditional)
                {
                    if (!ParametersByState.TryGetValue(origin.Value, out var parameters)) continue;

                    hasFoundMore |= AddStart(origin.Key, parameters.ToList());
                }
            }
            while (hasFoundMore);
        }

        /// <summary>Returns whether something new was added.</summary>
        private bool AddStart(AnimatorTransitionBase transition, List<string> parameters)
        {
            var destination = transition.destinationState;

            if (parameters.Count == 0 || destination == null || Ends(transition)) return false;

            if (!ParametersByState.TryGetValue(destination, out var known))
            {
                known = new HashSet<string>();
                ParametersByState[destination] = known;
            }

            var before = known.Count;

            known.UnionWith(parameters);

            return known.Count > before;
        }
    }
}
