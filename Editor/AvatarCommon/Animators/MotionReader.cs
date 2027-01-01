using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Inso.AvatarCommon
{
    /// <summary>
    /// Reads clips and blend trees once, and keeps a list of everything they change.
    /// </summary>
    internal sealed class MotionReader
    {
        private readonly Dictionary<AnimationClip, SimulatedClip> Clips = new();
        private readonly Dictionary<BlendTree, SimulatedBlendTree> Trees = new();
        private readonly Dictionary<AnimatorOutput, int> OutputIndexes = new();

        public readonly List<AnimatorOutput> Outputs = new();

        /// <summary>Outputs that some clip sets to anything but 0.</summary>
        public readonly HashSet<int> Moving = new();

        public SimulatedMotion Read(Motion motion)
        {
            return motion switch
            {
                AnimationClip clip when clip != null => ReadClip(clip),
                BlendTree tree when tree != null => ReadTree(tree),
                _ => null,
            };
        }

        private SimulatedClip ReadClip(AnimationClip clip)
        {
            if (Clips.TryGetValue(clip, out var known)) return known;

            var result = new SimulatedClip { Length = clip.length };

            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
            {
                var curve = AnimationUtility.GetEditorCurve(clip, binding);

                if (curve == null || curve.length == 0) continue;

                var output = IndexOf(new AnimatorOutput(binding));
                var firstValue = curve[0].value;
                var isConstant = curve.keys.All(key => Mathf.Approximately(key.value, firstValue));

                result.Curves.Add(new SimulatedClip.Curve
                {
                    Output = output,
                    FirstValue = firstValue,
                    Animated = isConstant ? null : curve
                });

                if (!isConstant || firstValue != 0)
                {
                    Moving.Add(output);
                }
            }

            Clips[clip] = result;

            return result;
        }

        private SimulatedBlendTree ReadTree(BlendTree tree)
        {
            if (Trees.TryGetValue(tree, out var known)) return known;

            var children = tree.children;

            if (tree.blendType == BlendTreeType.Simple1D)
            {
                children = children.OrderBy(child => child.threshold).ToArray();
            }

            var result = new SimulatedBlendTree
            {
                Type = tree.blendType,
                ParameterX = tree.blendParameter,
                ParameterY = tree.blendParameterY,
                IsNormalized = StateMachines.IsNormalized(tree),
                Children = children,
                Motions = children.Select(child => Read(child.motion)).ToArray()
            };

            Trees[tree] = result;

            return result;
        }

        private int IndexOf(AnimatorOutput output)
        {
            if (OutputIndexes.TryGetValue(output, out var known)) return known;

            var index = Outputs.Count;

            Outputs.Add(output);
            OutputIndexes[output] = index;

            return index;
        }
    }
}
