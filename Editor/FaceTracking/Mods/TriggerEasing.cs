using System;
using System.Linq;
using UnityEngine;

namespace Inso.FaceTracking
{
    /// <summary>How far an expression has to go before a mod reacts to it.</summary>
    internal static class TriggerEasing
    {
        /// <summary>
        /// How much easier each expression gets at sensitivity 1. Tuned in game with a Quest Pro.
        /// </summary>
        private static readonly (string Name, float Ease)[] Eases =
        {
            ("MouthStretch", 3.5f),
            ("Brow", 2.8f),
            ("Smile", 2.1f),
            ("Mouth", 2.1f),
            ("EyeLid", 2.1f)
        };

        // A trigger never needs more of an expression than this,
        // unless the mod already asked for more
        private const float MostNeeded = 0.9f;

        /// <param name="name">the tracking parameter without its folders.</param>
        public static float Ease(string name, TrackingSource source, float threshold, float sensitivity)
        {
            var side = threshold > source.Neutral ? 1 : -1;

            // Closing the eyes reaches the full range, only opening them wide does not
            if (ClosesEyes(source, side)) return threshold;

            var distance = (threshold - source.Neutral) * side;
            var eased = source.Neutral + (threshold - source.Neutral) / (EaseFor(name) * sensitivity);

            // A low sensitivity makes it harder, but it must stay possible
            var fullDistance = source.Directions.Max(direction => (direction.Value - source.Neutral) * side);
            var limit = Mathf.Max(fullDistance * MostNeeded, distance);
            var isPossible = (eased - source.Neutral) * side <= limit;

            return isPossible ? eased : source.Neutral + limit * side;
        }

        private static float EaseFor(string name)
        {
            foreach (var ease in Eases)
            {
                if (name.StartsWith(ease.Name, StringComparison.Ordinal)) return ease.Ease;
            }

            // Not tuned, so only the sensitivity counts
            return 1;
        }

        private static bool ClosesEyes(TrackingSource source, int side)
        {
            return source.Directions.Any(direction =>
                (direction.Value - source.Neutral) * side > 0
                && direction.Keys.All(key => key.StartsWith(VrcftSources.EyeClosedKeys, StringComparison.Ordinal)));
        }
    }
}
