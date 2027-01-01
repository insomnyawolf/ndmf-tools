using System.Collections.Generic;
using System.Linq;

namespace Inso.FaceTracking
{
    internal static class MappingOrder
    {
        /// <summary>
        /// In the order of VRChat's keys. For each key, the shape with its own name goes first.
        /// </summary>
        public static List<ShapeMapping> Sort(IEnumerable<ShapeMapping> mappings)
        {
            var keyOrder = new Dictionary<string, int>();

            foreach (var key in VrcftSources.NativeKeys)
            {
                keyOrder[key.ToString()] = keyOrder.Count;
            }

            return mappings
                .OrderBy(mapping => keyOrder[mapping.Key])
                .ThenByDescending(mapping => ShapeNames.Clean(mapping.Key) == ShapeNames.Clean(mapping.Shape))
                .ThenByDescending(mapping => ShapeNames.AreSimilar(mapping.Key, mapping.Shape))
                .ThenByDescending(mapping => mapping.Multiplier)
                .ToList();
        }
    }
}
