using System.Collections.Generic;
using System.Linq;
using Inso.AvatarCommon;
using UnityEditor.Animations;
using UnityEngine;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Makes mods that switch on at a certain expression, e.g. emotes,
    /// reachable with native tracking values.
    /// </summary>
    internal static class ModTriggers
    {
        private sealed class EasedTransition
        {
            public AnimatorTransitionBase Transition;
            public AnimatorCondition[] Conditions;
        }

        /// <summary>
        /// A copy with easier triggers, or null when it has none. The original is not changed.
        /// </summary>
        public static AnimatorController Ease(AnimatorController source, float sensitivity, ICollection<string> notes)
        {
            var hasTriggers = source.layers.Any(layer => EaseLayer(layer.stateMachine, sensitivity, new List<string>()).Count > 0);

            if (!hasTriggers) return null;

            var copy = ControllerCopy.Create(source);

            foreach (var layer in copy.layers)
            {
                var changes = new List<string>();

                foreach (var eased in EaseLayer(layer.stateMachine, sensitivity, changes))
                {
                    eased.Transition.conditions = eased.Conditions;
                }

                if (changes.Count > 0)
                {
                    notes.Add($"{layer.name}: {string.Join(", ", changes.Distinct())}");
                }
            }

            return copy;
        }

        /// <summary>
        /// All transitions of a layer that get easier, with their new conditions.
        /// </summary>
        private static List<EasedTransition> EaseLayer(AnimatorStateMachine machine, float sensitivity, ICollection<string> changes)
        {
            var eased = new List<EasedTransition>();

            if (machine == null) return eased;

            var startedStates = new StartedStates(machine);

            foreach (var transition in StateMachines.Transitions(machine))
            {
                var isEnding = startedStates.Ends(transition);
                var started = startedStates.StartedBefore(transition);
                var conditions = EaseConditions(transition, isEnding, started, sensitivity, changes);

                if (conditions != null)
                {
                    eased.Add(new EasedTransition { Transition = transition, Conditions = conditions });
                }
            }

            return eased;
        }

        /// <summary>The new conditions, or null when nothing changes.</summary>
        private static AnimatorCondition[] EaseConditions(AnimatorTransitionBase transition, bool isEnding, ICollection<string> started,
            float sensitivity, ICollection<string> changes)
        {
            var conditions = transition.conditions;
            var hasChanged = false;

            for (var i = 0; i < conditions.Length; i++)
            {
                var condition = conditions[i];
                var source = VrcftSources.Match(condition.parameter);

                if (source == null || !ComparesValue(condition)) continue;

                var isStarting = StartedStates.Starts(condition, source);

                if (!ShouldEase(isStarting, isEnding, started.Contains(condition.parameter))) continue;

                var name = VrcftSources.NameWithoutFolders(condition.parameter);
                var threshold = TriggerEasing.Ease(name, source, condition.threshold, sensitivity);

                if (Mathf.Approximately(threshold, condition.threshold)) continue;

                if (isStarting)
                {
                    changes.Add($"{name} {condition.threshold:0.##} > {threshold:0.##}");
                }

                conditions[i].threshold = threshold;
                hasChanged = true;
            }

            return hasChanged ? conditions : null;
        }

        private static bool ComparesValue(AnimatorCondition condition) =>
            condition.mode == AnimatorConditionMode.Greater || condition.mode == AnimatorConditionMode.Less;

        /// <summary>
        /// Only what an expression has to reach gets easier,
        /// together with the matching condition that ends it: on the way back to rest,
        /// or out of a state that the same expression started.
        /// Limits that block a mod, such as "not while smiling", stay as they are.
        /// </summary>
        private static bool ShouldEase(bool isStarting, bool isEnding, bool wasStarted)
        {
            if (isStarting) return !isEnding;

            return isEnding || wasStarted;
        }
    }
}
