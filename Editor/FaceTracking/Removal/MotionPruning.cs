using System.Collections.Generic;
using System.Linq;
using Inso.AvatarCommon;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Inso.FaceTracking
{
    internal static class MotionPruning
    {
        /// <summary>
        /// A copy with only what moves the wanted outputs, or null when nothing does.
        /// The original is not changed.
        /// </summary>
        /// <param name="found">gets the outputs that it moves.</param>
        public static Motion Prune(Motion motion, ICollection<AnimatorOutput> wanted, ISet<AnimatorOutput> found)
        {
            return motion switch
            {
                AnimationClip clip => PruneClip(clip, wanted, found),
                BlendTree tree => PruneTree(tree, wanted, found),
                _ => null,
            };
        }

        private static AnimationClip PruneClip(AnimationClip clip, ICollection<AnimatorOutput> wanted, ISet<AnimatorOutput> found)
        {
            var all = AnimationUtility.GetCurveBindings(clip);
            var used = all.Where(binding => wanted.Contains(new AnimatorOutput(binding))).ToList();

            if (used.Count == 0) return null;

            found.UnionWith(used.Select(binding => new AnimatorOutput(binding)));

            if (used.Count == all.Length) return clip;

            var pruned = new AnimationClip { name = clip.name };

            foreach (var binding in used)
            {
                AnimationUtility.SetEditorCurve(pruned, binding, AnimationUtility.GetEditorCurve(clip, binding));
            }

            return pruned;
        }

        private static BlendTree PruneTree(BlendTree tree, ICollection<AnimatorOutput> wanted, ISet<AnimatorOutput> found)
        {
            var children = tree.children;

            for (var i = 0; i < children.Length; i++)
            {
                children[i].motion = Prune(children[i].motion, wanted, found);
            }

            if (children.All(child => child.motion == null)) return null;

            var pruned = AssetCopy.Of(tree);

            pruned.children = CanDropChildren(tree)
                ? children.Where(child => child.motion != null).ToArray()
                : FillEmptyChildren(children);

            return pruned;
        }

        /// <summary>
        /// In other blend trees, the weight of each child depends on which others there are.
        /// </summary>
        private static bool CanDropChildren(BlendTree tree) =>
            tree.blendType == BlendTreeType.Direct && !StateMachines.IsNormalized(tree);

        private static ChildMotion[] FillEmptyChildren(ChildMotion[] children)
        {
            for (var i = 0; i < children.Length; i++)
            {
                if (children[i].motion == null)
                {
                    children[i].motion = new AnimationClip { name = "Empty" };
                }
            }

            return children;
        }
    }
}
