using System.Collections.Generic;
using System.Linq;
using Inso.AvatarCommon;
using UnityEditor.Animations;

namespace Inso.FaceTracking
{
    /// <summary>Which outputs a motion writes, by their number.</summary>
    internal static class MotionWrites
    {
        /// <summary>What any of its clips writes.</summary>
        public static HashSet<int> Sometimes(SimulatedMotion motion)
        {
            return motion switch
            {
                SimulatedClip clip => OfClip(clip),
                SimulatedBlendTree tree => tree.Motions.SelectMany(Sometimes).ToHashSet(),
                _ => new HashSet<int>(),
            };
        }

        /// <summary>What it writes no matter which of its clips play.</summary>
        public static HashSet<int> Always(SimulatedMotion motion)
        {
            return motion switch
            {
                SimulatedClip clip => OfClip(clip),
                SimulatedBlendTree tree => OfTree(tree),
                _ => new HashSet<int>(),
            };
        }

        /// <summary>What any of its clips sets to something else than 0.</summary>
        public static HashSet<int> Moved(SimulatedMotion motion)
        {
            return motion switch
            {
                SimulatedClip clip => clip.Curves
                    .Where(curve => curve.Animated != null || curve.FirstValue != 0)
                    .Select(curve => curve.Output)
                    .ToHashSet(),
                SimulatedBlendTree tree => tree.Motions.SelectMany(Moved).ToHashSet(),
                _ => new HashSet<int>(),
            };
        }

        private static HashSet<int> OfClip(SimulatedClip clip) => clip.Curves.Select(curve => curve.Output).ToHashSet();

        private static HashSet<int> OfTree(SimulatedBlendTree tree)
        {
            var children = tree.Motions.Select(Always).ToList();

            // The children of a direct tree play at the same time.
            // In the others only some of them do, so all have to write it
            if (tree.Type == BlendTreeType.Direct) return children.SelectMany(child => child).ToHashSet();

            var shared = children.FirstOrDefault() ?? new HashSet<int>();

            foreach (var child in children)
            {
                shared.IntersectWith(child);
            }

            return shared;
        }
    }
}
