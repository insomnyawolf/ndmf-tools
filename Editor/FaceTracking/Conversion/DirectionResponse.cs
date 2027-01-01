using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Inso.FaceTracking
{
    /// <summary>
    /// How the outputs of an animator respond when one tracking input moves in one direction.
    /// </summary>
    internal sealed class DirectionResponse
    {
        private const int CurveSamples = 40;

        // Half of the input should give about half of the response
        private const float LowestStraightHalf = 0.45f;
        private const float HighestStraightHalf = 0.55f;

        private readonly AnimatorProbe Probe;
        private readonly TrackingSource Source;
        private readonly SourceDirection Direction;
        private readonly List<float[]> Neutral;
        private readonly List<float[]> Full;

        // Many inputs of a template move nothing on an avatar,
        // so these are only simulated when needed
        private List<float[]> Half;
        private List<List<float[]>> Samples;

        /// <param name="neutral">what the animator writes while nothing is tracked.</param>
        public DirectionResponse(AnimatorProbe probe, TrackingSource source, SourceDirection direction, List<float[]> neutral)
        {
            Probe = probe;
            Source = source;
            Direction = direction;
            Neutral = neutral;
            Full = PoseAt(1);
        }

        /// <summary>How much an output changes when the input is at its maximum.</summary>
        public float AtFull(int output) => Difference(Full, Neutral, output);

        /// <summary>Whether the output is not at about half way when the input is.</summary>
        public bool IsBent(int output)
        {
            Half ??= PoseAt(0.5f);

            var ratio = Difference(Half, Neutral, output) / AtFull(output);

            return ratio < LowestStraightHalf || ratio > HighestStraightHalf;
        }

        /// <summary>
        /// The response in evenly spaced steps of the input, where 1 is the full response.
        /// </summary>
        public List<float> Curve(int output)
        {
            Samples ??= Enumerable.Range(0, CurveSamples + 1)
                .Select(sample => PoseAt(sample / (float)CurveSamples))
                .ToList();

            var full = AtFull(output);

            return Samples.Select(pose => Difference(pose, Neutral, output) / full).ToList();
        }

        private List<float[]> PoseAt(float amount)
        {
            // The exact end value, without rounding by the interpolation
            var value = amount == 1 ? Direction.Value : Mathf.Lerp(Source.Neutral, Direction.Value, amount);

            return Probe.Evaluate(new Dictionary<string, float> { [Source.Name] = value });
        }

        /// <summary>The largest increase of an output in any state.</summary>
        public static float Difference(List<float[]> pose, List<float[]> neutral, int output)
        {
            var largest = 0f;

            for (var state = 0; state < pose.Count; state++)
            {
                largest = Mathf.Max(largest, pose[state][output] - neutral[state][output]);
            }

            return largest;
        }
    }
}
