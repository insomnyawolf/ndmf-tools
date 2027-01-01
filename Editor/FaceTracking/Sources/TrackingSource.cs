using System.Collections.Generic;

namespace Inso.FaceTracking
{
    /// <summary>
    /// A value that VRCFaceTracking can send, such as JawOpen or SmileFrownRight.
    /// </summary>
    internal sealed class TrackingSource
    {
        public string Name;

        /// <summary>The value while the face is at rest.</summary>
        public float Neutral;

        public readonly List<SourceDirection> Directions = new();

        /// <summary>The whole value as a native expression.</summary>
        public string Expression;
    }

    /// <summary>
    /// One way in which a value can move away from rest.
    /// SmileFrown has two: up for a smile, down for a frown.
    /// </summary>
    internal sealed class SourceDirection
    {
        /// <summary>The value at the end of this direction.</summary>
        public float Value;

        public string[] Keys;

        /// <summary>How far it is, from 0 to 1, as a native expression.</summary>
        public string Strength;
    }
}
