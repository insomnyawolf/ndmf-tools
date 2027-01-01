using System;
using UnityEngine;

namespace Inso.BlendshapeSync
{
    /// <summary>
    /// A blendshape of a mesh that follows the one with the same name on another mesh.
    /// </summary>
    internal readonly struct BlendshapeMatch : IEquatable<BlendshapeMatch>
    {
        public readonly SkinnedMeshRenderer Source;
        public readonly SkinnedMeshRenderer Target;
        public readonly string ShapeName;

        public BlendshapeMatch(SkinnedMeshRenderer source, SkinnedMeshRenderer target, string shapeName)
        {
            Source = source;
            Target = target;
            ShapeName = shapeName;
        }

        public bool Equals(BlendshapeMatch other)
        {
            return Source == other.Source && Target == other.Target && ShapeName == other.ShapeName;
        }

        public override bool Equals(object other) => other is BlendshapeMatch match && Equals(match);

        public override int GetHashCode() => HashCode.Combine(Source, Target, ShapeName);
    }
}
