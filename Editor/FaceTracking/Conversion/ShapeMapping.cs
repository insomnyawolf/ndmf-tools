
namespace Inso.FaceTracking
{
    internal sealed class ShapeMapping
    {
        /// <summary>More than this is a mistake in the old animator.</summary>
        public const float MaxMultiplier = 10;

        public string Key;
        public string Shape;

        /// <summary>The old tracking input it was found with.</summary>
        public string Source;

        public float Multiplier;

        /// <summary>
        /// Native expression that follows a bent response of the old animator, at multiplier 1.
        /// Null when a straight line fits.
        /// </summary>
        public string Curve;

        /// <summary>
        /// Multiplier for a blendshape set that does the same as the curve.
        /// Null when only an expression can follow it.
        /// </summary>
        public float? MultiplierForSet;

        public string Note = "";

        /// <summary>Off when full native detail covers it.</summary>
        public bool IsEnabled = true;

        /// <summary>Goes in front of the mapping in texts.</summary>
        public string StateText => IsEnabled ? "" : "(off) ";

        /// <summary>Switches the mapping off in favour of a better one.</summary>
        public void Replace(string note)
        {
            if (!IsEnabled) return;

            IsEnabled = false;
            Note = note;
        }
    }
}
