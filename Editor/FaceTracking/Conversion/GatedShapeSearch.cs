using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Inso.FaceTracking
{
    /// <summary>Two tracking inputs that move a shape together.</summary>
    internal sealed class GatedShape
    {
        public TrackingSource Source;
        public SourceDirection Direction;
        public TrackingSource Gate;
        public SourceDirection GateDirection;

        /// <summary>How far the shape moves with both at their maximum.</summary>
        public float Response;
    }

    /// <summary>
    /// Looks for the two inputs that move a shape which neither of them moves alone.
    /// </summary>
    internal sealed class GatedShapeSearch
    {
        // Amounts of both inputs to compare with a multiplication
        private static readonly Vector2[] TestAmounts =
        {
            new Vector2(1, 0.5f), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f),
            new Vector2(0.25f, 0.75f), new Vector2(1, 0), new Vector2(0, 1)
        };

        // How much more a pair has to move the shape to be better than another one
        private const float SmallestGain = 0.01f;

        // How far the response may be from an exact multiplication
        private const float ProductTolerance = 0.05f;

        private readonly AnimatorProbe Probe;
        private readonly List<float[]> Neutral;
        private readonly int Output;
        private readonly string Shape;

        public GatedShapeSearch(AnimatorProbe probe, List<float[]> neutral, int output, string shape)
        {
            Probe = probe;
            Neutral = neutral;
            Output = output;
            Shape = shape;
        }

        /// <summary>The pair that moves the shape the most, or null when none does.</summary>
        public GatedShape FindStrongest()
        {
            // Inputs named like the shape go first, so that they become its key
            var sources = Probe.OutputSources[Output]
                .Select(name => VrcftSources.All[name])
                .OrderByDescending(IsNamedLikeShape)
                .ToList();

            GatedShape strongest = null;

            for (var i = 0; i < sources.Count; i++)
            {
                foreach (var pair in PairsWith(sources[i], sources.Skip(i + 1)))
                {
                    pair.Response = ResponseAt(pair, 1, 1);

                    if (pair.Response > (strongest?.Response ?? 0) + SmallestGain)
                    {
                        strongest = pair;
                    }
                }
            }

            return strongest;
        }

        private bool IsNamedLikeShape(TrackingSource source)
        {
            return source.Directions.Any(direction => direction.Keys.Any(key => ShapeNames.AreSimilar(key, Shape)));
        }

        /// <summary>
        /// Swapping the two inputs gives the same pose, so each pair is only made once.
        /// </summary>
        private static IEnumerable<GatedShape> PairsWith(TrackingSource source, IEnumerable<TrackingSource> gates)
        {
            return
                from direction in source.Directions
                from gate in gates
                from gateDirection in gate.Directions
                select new GatedShape
                {
                    Source = source,
                    Direction = direction,
                    Gate = gate,
                    GateDirection = gateDirection
                };
        }

        /// <summary>Whether the shape follows the first input multiplied by the second.</summary>
        public bool IsProduct(GatedShape pair)
        {
            foreach (var amounts in TestAmounts)
            {
                var response = ResponseAt(pair, amounts.x, amounts.y) / pair.Response;

                if (Mathf.Abs(response - amounts.x * amounts.y) >= ProductTolerance) return false;
            }

            return true;
        }

        private float ResponseAt(GatedShape pair, float amount, float gateAmount)
        {
            var pose = Probe.Evaluate(new Dictionary<string, float>
            {
                [pair.Source.Name] = Mathf.Lerp(pair.Source.Neutral, pair.Direction.Value, amount),
                [pair.Gate.Name] = Mathf.Lerp(pair.Gate.Neutral, pair.GateDirection.Value, gateAmount)
            });

            return DirectionResponse.Difference(pose, Neutral, Output);
        }
    }
}
