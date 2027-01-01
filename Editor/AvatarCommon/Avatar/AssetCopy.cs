using UnityEngine;

namespace Inso.AvatarCommon
{
    internal static class AssetCopy
    {
        /// <summary>
        /// Unity adds "(Clone)" to the name of a copy, this keeps the original one.
        /// </summary>
        public static T Of<T>(T original) where T : Object
        {
            var copy = Object.Instantiate(original);

            copy.name = original.name;

            return copy;
        }
    }
}
