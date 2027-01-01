using System.Collections.Generic;
using System.Linq;
using Inso.AvatarCommon;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDKBase;

namespace Inso.Optimization
{
    internal sealed class AnimatorFacts
    {
        private readonly AvatarFacts Facts;
        private readonly AnimatorController Controller;
        private readonly HashSet<Motion> SeenMotions = new();

        public AnimatorFacts(AvatarFacts facts, AnimatorController controller)
        {
            Facts = facts;
            Controller = controller;
        }

        public void Collect()
        {
            foreach (var name in ParameterReads.OutsideMotions(Controller))
            {
                Facts.MarkRead(name);
            }

            var layers = Controller.layers;

            foreach (var layer in layers)
            {
                CollectConditions(layer.stateMachine);
                CollectMachineBehaviours(layer.stateMachine);

                var isSynced = layer.syncedLayerIndex >= 0;
                var machine = isSynced ? layers[layer.syncedLayerIndex].stateMachine : layer.stateMachine;

                foreach (var state in StateMachines.States(machine))
                {
                    // A synced layer plays the states of another one,
                    // with its own motions and behaviours
                    var motion = isSynced ? layer.GetOverrideMotion(state) : state.motion;

                    CollectMotion(motion);
                    CollectStateSettings(state, motion);
                    CollectBehaviours(isSynced ? layer.GetOverrideBehaviours(state) : state.behaviours);
                }
            }
        }

        /// <param name="motion">what the state plays in this layer.</param>
        private void CollectStateSettings(AnimatorState state, Motion motion)
        {
            // A negative speed plays backwards, and a negative offset starts near the end
            if (state.speedParameterActive)
            {
                Facts.MarkSignRead(state.speedParameter);
            }

            if (state.cycleOffsetParameterActive)
            {
                Facts.MarkSignRead(state.cycleOffsetParameter);
            }

            // Before its start, a clip stays at its first frame unless it loops
            if (state.timeParameterActive && HasLoopingClip(motion))
            {
                Facts.MarkSignRead(state.timeParameter);
            }
        }

        private static bool HasLoopingClip(Motion motion)
        {
            return motion switch
            {
                AnimationClip clip => clip.isLooping,
                BlendTree tree => tree.children.Any(child => HasLoopingClip(child.motion)),
                _ => false,
            };
        }

        private void CollectConditions(AnimatorStateMachine machine)
        {
            foreach (var transition in StateMachines.Transitions(machine))
            {
                foreach (var condition in transition.conditions)
                {
                    if (!Facts.TryGet(condition.parameter, out var facts)) continue;

                    facts.AddCompared(HighestCompared(condition));

                    if (ComparesBelowZero(condition))
                    {
                        facts.IsSignRead = true;
                    }
                }
            }
        }

        private static int HighestCompared(AnimatorCondition condition)
        {
            return condition.mode switch
            {
                AnimatorConditionMode.If or AnimatorConditionMode.IfNot => 1,
                AnimatorConditionMode.Greater => Mathf.FloorToInt(condition.threshold) + 1,
                _ => Mathf.CeilToInt(condition.threshold),
            };
        }

        /// <summary>Whether some value below 0 gives another result than 0 itself.</summary>
        private static bool ComparesBelowZero(AnimatorCondition condition)
        {
            return condition.mode switch
            {
                AnimatorConditionMode.Less => condition.threshold <= 0,
                _ => condition.threshold < 0,
            };
        }

        private void CollectMotion(Motion motion)
        {
            if (motion == null || !SeenMotions.Add(motion)) return;

            if (motion is BlendTree tree)
            {
                CollectTree(tree);
            }
            else if (motion is AnimationClip clip)
            {
                CollectClip(clip);
            }
        }

        private void CollectTree(BlendTree tree)
        {
            foreach (var child in tree.children)
            {
                CollectChildPosition(tree, child);
                CollectMotion(child.motion);
            }
        }

        private void CollectChildPosition(BlendTree tree, ChildMotion child)
        {
            if (tree.blendType == BlendTreeType.Direct)
            {
                Facts.MarkRead(child.directBlendParameter);
                return;
            }

            if (tree.blendType == BlendTreeType.Simple1D)
            {
                AddBlend(tree.blendParameter, child.threshold);

                // Below its lowest child, a tree stays at that child
                if (child.threshold < 0)
                {
                    Facts.MarkSignRead(tree.blendParameter);
                }

                return;
            }

            AddBlend(tree.blendParameter, child.position.x);
            AddBlend(tree.blendParameterY, child.position.y);

            // The weights in a 2D tree keep changing outside of its children
            Facts.MarkSignRead(tree.blendParameter);
            Facts.MarkSignRead(tree.blendParameterY);
        }

        private void AddBlend(string parameter, float childPosition)
        {
            if (!Facts.TryGet(parameter, out var facts)) return;

            facts.IsRead = true;
            facts.AddCompared(Mathf.CeilToInt(childPosition));
        }

        /// <summary>Clips can animate the parameters of the animator itself.</summary>
        private void CollectClip(AnimationClip clip)
        {
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
            {
                var output = new AnimatorOutput(binding);

                if (output.IsParameter && Facts.TryGet(output.Property, out var facts))
                {
                    facts.AddUnknown($"animated by '{clip.name}'");
                }
            }
        }

        private void CollectMachineBehaviours(AnimatorStateMachine machine)
        {
            foreach (var nested in StateMachines.Machines(machine))
            {
                CollectBehaviours(nested.behaviours);
            }
        }

        private void CollectBehaviours(IEnumerable<StateMachineBehaviour> behaviours)
        {
            foreach (var behaviour in behaviours)
            {
                // Behaviours of a script that is not installed
                if (behaviour == null) continue;

                if (behaviour is VRC_AvatarParameterDriver driver)
                {
                    CollectDriver(driver);
                }
                else
                {
                    Facts.MarkAllMentioned(behaviour, $"a {behaviour.GetType().Name} in '{Controller.name}'");
                }
            }
        }

        private void CollectDriver(VRC_AvatarParameterDriver driver)
        {
            foreach (var change in driver.parameters)
            {
                Facts.MarkRead(change.source);
                Facts.MarkSignRead(change.source);

                if (Facts.TryGet(change.name, out var facts))
                {
                    AddChange(facts, change);
                }
            }
        }

        private void AddChange(ParameterFacts facts, VRC_AvatarParameterDriver.Parameter change)
        {
            switch (change.type)
            {
                case VRC_AvatarParameterDriver.ChangeType.Set:
                    facts.AddValue(change.value);
                    break;

                case VRC_AvatarParameterDriver.ChangeType.Random:
                    facts.AddRange(change.valueMin, change.valueMax);
                    break;

                default:
                    // Adding starts from the current value, so a lost sign would carry on
                    if (change.type == VRC_AvatarParameterDriver.ChangeType.Add)
                    {
                        facts.IsSignRead = true;
                    }

                    facts.AddUnknown($"a parameter driver in '{Controller.name}' calculates it ({change.type})");
                    break;
            }
        }
    }
}
