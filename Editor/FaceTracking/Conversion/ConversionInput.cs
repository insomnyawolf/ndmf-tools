using UnityEngine;

namespace Inso.FaceTracking
{
    /// <summary>An animator controller or blend tree, and where the avatar uses it.</summary>
    internal sealed class ConversionInput
    {
        public Object Asset;
        public Transform Owner;

        /// <summary>Where animation paths start. Usually the owner.</summary>
        public Transform PathRoot;
    }
}
