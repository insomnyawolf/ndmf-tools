using System.Collections.Generic;
using UnityEngine;

namespace Inso.FaceTracking
{
    internal static class CurveExpression
    {
        // With more corners it gets too detailed for VRChat's expression limits
        private const int MaxCorners = 9;

        // A response that stays this close to a straight line is not worth a curve
        private const float StraightTolerance = 0.02f;

        // How far a sample has to be off the line between its neighbours to be a corner
        private const float CornerTolerance = 0.002f;

        // Pieces flatter than this add nothing
        private const float SmallestSlope = 0.001f;

        /// <summary>
        /// Turns evenly spaced samples (0 to 1) into a sum of straight pieces,
        /// or null when one straight line is close enough.
        /// </summary>
        public static string Create(string strength, IReadOnlyList<float> samples)
        {
            if (IsStraight(samples)) return null;

            var corners = FindCorners(samples);

            if (corners.Count > MaxCorners) return null;

            var last = (float)(samples.Count - 1);
            var pieces = new List<string>();

            for (var i = 1; i < corners.Count; i++)
            {
                var start = corners[i - 1];
                var end = corners[i];
                var from = start / last;
                var to = end / last;
                var slope = (samples[end] - samples[start]) / (to - from);

                if (Mathf.Abs(slope) < SmallestSlope) continue;

                pieces.Add(Piece(strength, from, to, slope));
            }

            return pieces.Count == 0 ? null : string.Join(" + ", pieces);
        }

        /// <summary>
        /// The multiplier that does the same as the curve when it rises straight to full strength
        /// and stays there, or null.
        /// It counts on VRChat stopping blendshape sets at full strength,
        /// as its documentation suggests.
        /// </summary>
        public static float? MultiplierForSet(IReadOnlyList<float> samples)
        {
            var corners = FindCorners(samples);

            if (corners.Count != 3) return null;

            var last = samples.Count - 1;
            var corner = corners[1];
            var isFullFromCorner = Mathf.Abs(samples[corner] - samples[last]) < SmallestSlope;

            if (!isFullFromCorner) return null;

            var multiplier = last / (float)corner;

            return multiplier <= ShapeMapping.MaxMultiplier ? multiplier : null;
        }

        private static bool IsStraight(IReadOnlyList<float> samples)
        {
            var last = (float)(samples.Count - 1);

            for (var i = 0; i < samples.Count; i++)
            {
                if (Mathf.Abs(samples[i] - i / last) >= StraightTolerance) return false;
            }

            return true;
        }

        /// <summary>
        /// The samples where the line changes direction, with the first and last one.
        /// </summary>
        private static List<int> FindCorners(IReadOnlyList<float> samples)
        {
            var corners = new List<int> { 0 };

            for (var i = 1; i < samples.Count - 1; i++)
            {
                var straight = (samples[i - 1] + samples[i + 1]) / 2;

                if (Mathf.Abs(samples[i] - straight) > CornerTolerance)
                {
                    corners.Add(i);
                }
            }

            corners.Add(samples.Count - 1);

            return corners;
        }

        /// <summary>The part of the line between two corners.</summary>
        private static string Piece(string strength, float from, float to, float slope)
        {
            var start = from == 0 ? strength : $"{strength} - {VrcftSources.Number(from)}";

            return $"clamp({start}, 0, {VrcftSources.Number(to - from)}) * {VrcftSources.Number(slope)}";
        }
    }
}
