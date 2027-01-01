using System.Collections.Generic;
using System.Linq;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Several native keys combined into one value, following VRCFT's own formulas.
    /// </summary>
    internal sealed class KeyMix
    {
        private sealed class Part
        {
            public string Key;
            public float Share;
        }

        private readonly List<Part> Parts = new();

        // The strongest key counts instead of the sum
        private bool IsStrongest;

        // Used instead of the text made from the shares. Null for most mixes
        private string ExactText;

        public string[] Keys => Parts.Select(part => part.Key).ToArray();

        public static KeyMix Average(params string[] keys)
        {
            var mix = new KeyMix();

            foreach (var key in keys)
            {
                mix.Add(key, 1f / keys.Length);
            }

            return mix;
        }

        /// <summary>The average of the left and right version of each key.</summary>
        public static KeyMix BothSides(params string[] keys)
        {
            var sides = keys.SelectMany(key => new[] { key + "Right", key + "Left" });

            return Average(sides.ToArray());
        }

        /// <summary>The strongest of the left and right version of each key.</summary>
        public static KeyMix StrongestSide(params string[] keys)
        {
            var mix = BothSides(keys);

            mix.IsStrongest = true;

            return mix;
        }

        public static KeyMix Strongest(params string[] keys)
        {
            var mix = Average(keys);

            mix.IsStrongest = true;

            return mix;
        }

        public static KeyMix AverageOf(params KeyMix[] mixes)
        {
            var mix = Combine(mixes);
            var isPlain = mixes.All(part => part.ExactText == null && !part.IsStrongest);

            if (!isPlain)
            {
                var texts = mixes.Select(part => part.ToExpression());

                mix.ExactText = $"({string.Join(" + ", texts)}) * {VrcftSources.Number(1f / mixes.Length)}";
            }

            return mix;
        }

        private static KeyMix Combine(KeyMix[] mixes)
        {
            var result = new KeyMix();

            foreach (var mix in mixes)
            {
                foreach (var part in mix.Parts)
                {
                    result.Add(part.Key, part.Share / mixes.Length);
                }
            }

            return result;
        }

        /// <summary>
        /// VRCFT's own mix, but a headset that only reports the pull can still reach a full smile.
        /// </summary>
        public static KeyMix Smile(string side)
        {
            var mix = new KeyMix();

            mix.Add("MouthCornerPull" + side, 0.8f);
            mix.Add("MouthCornerSlant" + side, 0.2f);
            mix.ExactText = $"max(MouthCornerPull{side}, MouthCornerPull{side} * 0.8 + MouthCornerSlant{side} * 0.2)";

            return mix;
        }

        public static KeyMix Sad(string side) => Strongest("MouthFrown" + side, "MouthStretch" + side);

        public static KeyMix BrowDown(string side)
        {
            var mix = new KeyMix();

            mix.Add("BrowLowerer" + side, 0.75f);
            mix.Add("BrowPinch" + side, 0.25f);

            return mix;
        }

        public static KeyMix BrowUp(string side)
        {
            var mix = new KeyMix();

            mix.Add("BrowOuterUp" + side, 0.6f);
            mix.Add("BrowInnerUp" + side, 0.4f);

            return mix;
        }

        private void Add(string key, float share) => Parts.Add(new Part { Key = key, Share = share });

        public string ToExpression()
        {
            if (ExactText != null) return ExactText;
            if (IsStrongest) return Keys.Aggregate((strongest, key) => $"max({strongest}, {key})");

            var firstShare = Parts[0].Share;

            if (Parts.Count == 1 && firstShare == 1) return Parts[0].Key;

            var isAverage = Parts.Count > 1 && Parts.All(part => part.Share == firstShare);

            if (isAverage) return $"({string.Join(" + ", Keys)}) * {VrcftSources.Number(firstShare)}";

            var weighted = Parts.Select(part => $"{part.Key} * {VrcftSources.Number(part.Share)}");

            return $"({string.Join(" + ", weighted)})";
        }
    }
}
