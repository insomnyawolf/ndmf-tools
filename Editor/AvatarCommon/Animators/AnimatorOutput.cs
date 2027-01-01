using System;
using UnityEditor;
using UnityEngine;

namespace Inso.AvatarCommon
{
    /// <summary>
    /// Something that an animation changes, such as a blendshape, a bone or an animator parameter.
    /// </summary>
    internal readonly struct AnimatorOutput : IEquatable<AnimatorOutput>
    {
        private const string BlendshapePrefix = "blendShape.";

        public readonly string Path;
        public readonly Type Type;
        public readonly string Property;

        public AnimatorOutput(string path, Type type, string property)
        {
            Path = path;
            Type = type;
            Property = property;
        }

        public AnimatorOutput(EditorCurveBinding binding) : this(binding.path, binding.type, binding.propertyName) { }

        public bool IsBlendshape => Type == typeof(SkinnedMeshRenderer) && Property.StartsWith(BlendshapePrefix, StringComparison.Ordinal);

        public bool IsParameter => Type == typeof(Animator) && Path == "";

        /// <summary>Only for blendshapes.</summary>
        public string ShapeName => Property.Substring(BlendshapePrefix.Length);

        public bool Equals(AnimatorOutput other) => Path == other.Path && Type == other.Type && Property == other.Property;

        public override bool Equals(object other) => other is AnimatorOutput output && Equals(output);

        public override int GetHashCode() => (Path, Type, Property).GetHashCode();
    }
}
