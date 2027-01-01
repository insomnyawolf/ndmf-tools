using System;
using System.Collections.Generic;
using UnityEditor.Animations;
using UnityEngine;

namespace Inso.AvatarCommon
{
    /// <summary>
    /// A clip or blend tree in a form that can be played quickly, many times,
    /// without Unity's animator.
    /// </summary>
    internal abstract class SimulatedMotion
    {
        private const float SmallestWeight = 1e-5f;

        /// <summary>
        /// Adds what this motion writes to the outputs, scaled by its weight.
        /// Time goes from 0 to 1.
        /// </summary>
        public void Play(float weight, float time, Dictionary<string, float> parameters, float[] outputs)
        {
            if (Mathf.Abs(weight) < SmallestWeight) return;

            PlayWeighted(weight, time, parameters, outputs);
        }

        protected abstract void PlayWeighted(float weight, float time, Dictionary<string, float> parameters, float[] outputs);
    }

    internal sealed class SimulatedClip : SimulatedMotion
    {
        public sealed class Curve
        {
            /// <summary>Index in the list of outputs.</summary>
            public int Output;
            public float FirstValue;
            /// <summary>Null when the value never changes.</summary>
            public AnimationCurve Animated;
        }

        public float Length;
        public readonly List<Curve> Curves = new();

        protected override void PlayWeighted(float weight, float time, Dictionary<string, float> parameters, float[] outputs)
        {
            foreach (var curve in Curves)
            {
                var value = curve.Animated == null ? curve.FirstValue : curve.Animated.Evaluate(time * Length);
                outputs[curve.Output] += weight * value;
            }
        }
    }

    internal sealed class SimulatedBlendTree : SimulatedMotion
    {
        // Keeps a normalized tree from dividing by zero while all its parameters are 0
        private const float SmallestTotal = 1e-5f;

        public BlendTreeType Type;
        public string ParameterX;
        public string ParameterY;
        public bool IsNormalized;
        /// <summary>For 1D trees these are sorted by threshold.</summary>
        public ChildMotion[] Children;
        /// <summary>The motion of each child. Null where a child has none.</summary>
        public SimulatedMotion[] Motions;

        protected override void PlayWeighted(float weight, float time, Dictionary<string, float> parameters, float[] outputs)
        {
            if (Children.Length == 0) return;

            var weights = ChildWeights(parameters);

            for (var i = 0; i < Children.Length; i++)
            {
                Motions[i]?.Play(weight * weights[i], time, parameters, outputs);
            }
        }

        private float[] ChildWeights(Dictionary<string, float> parameters)
        {
            return Type switch
            {
                BlendTreeType.Direct => DirectWeights(parameters),
                BlendTreeType.Simple1D => BlendTreeWeights.OneDimensional(Children, ValueOf(ParameterX, parameters)),
                BlendTreeType.SimpleDirectional2D => BlendTreeWeights.SimpleDirectional(Children, Point(parameters)),
                BlendTreeType.FreeformDirectional2D => BlendTreeWeights.Freeform(Children, Point(parameters), isDirectional: true),
                BlendTreeType.FreeformCartesian2D => BlendTreeWeights.Freeform(Children, Point(parameters), isDirectional: false),
                _ => throw new ArgumentOutOfRangeException(nameof(Type), Type, "Unknown blend tree type"),
            };
        }

        /// <summary>Where a 2D tree is between its children.</summary>
        private Vector2 Point(Dictionary<string, float> parameters) =>
            new Vector2(ValueOf(ParameterX, parameters), ValueOf(ParameterY, parameters));

        private float[] DirectWeights(Dictionary<string, float> parameters)
        {
            var weights = new float[Children.Length];
            double total = 0;

            for (var i = 0; i < Children.Length; i++)
            {
                weights[i] = Mathf.Max(0, ValueOf(Children[i].directBlendParameter, parameters));
                total += weights[i];
            }

            if (!IsNormalized) return weights;

            var divisor = Mathf.Max(SmallestTotal, (float)total);

            for (var i = 0; i < weights.Length; i++)
            {
                weights[i] /= divisor;
            }

            return weights;
        }

        private static float ValueOf(string parameter, Dictionary<string, float> parameters)
        {
            // Unity also uses 0 for parameters that are not set or do not exist
            if (parameter == null) return 0;

            return parameters.TryGetValue(parameter, out var value) ? value : 0;
        }
    }
}
