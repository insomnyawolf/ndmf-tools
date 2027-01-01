using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    internal static class ShapeNames
    {
        private static readonly string[] UpperFaceAreas = { "brow", "eye", "nose", "cheek" };
        private static readonly string[] Sides = { "Left", "Right" };

        // The SDK keeps its list of names internal
        private const string AutoFillType = "VRC.SDK3A.Editor.FaceTrackingAutoFill";
        private const string AutoFillMethod = "GetNamesForFaceTrackingKey";

        private static readonly MethodInfo AutoFillNames = FindAutoFillNames();

        /// <summary>
        /// Whether the SDK's list was found. Without it only exact names are used.
        /// </summary>
        public static bool HasOtherNames => AutoFillNames != null;

        /// <summary>
        /// Without the differences in spelling: Jaw_Open and jawOpen are the same shape.
        /// </summary>
        public static string Clean(string name) => name.Replace("_", "").ToLowerInvariant();

        /// <summary>Whether one name starts with the other, e.g. JawOpen and JawOpenWide.</summary>
        public static bool AreSimilar(string key, string shape)
        {
            var cleanKey = Clean(key);
            var cleanShape = Clean(shape);

            return cleanKey.StartsWith(cleanShape, StringComparison.Ordinal) || cleanShape.StartsWith(cleanKey, StringComparison.Ordinal);
        }

        /// <summary>
        /// Upper face area of a key or shape, or null for the mouth, jaw and tongue.
        /// </summary>
        public static string UpperFaceArea(string name)
        {
            var cleanName = Clean(name);

            return UpperFaceAreas.FirstOrDefault(area => cleanName.StartsWith(area, StringComparison.Ordinal));
        }

        /// <summary>
        /// Names that other face tracking standards, such as SRanipal,
        /// ARKit and FACS, use for a key.
        /// </summary>
        public static IEnumerable<string> OtherNames(VRCAvatarDescriptor.FaceTrackingKey key)
        {
            if (!HasOtherNames) return Array.Empty<string>();

            var names = (IEnumerable<string>)AutoFillNames.Invoke(null, new object[] { key });

            // The SDK list has the FACS lip suck names under two funnel keys by mistake
            var isFunnel = key.ToString().StartsWith("LipFunnel", StringComparison.Ordinal);

            return names.Where(name => !(isFunnel && name.StartsWith("LIP_SUCK", StringComparison.Ordinal)));
        }

        private static MethodInfo FindAutoFillNames()
        {
            var type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType(AutoFillType))
                .FirstOrDefault(found => found != null);

            var visibility = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
            var method = type?.GetMethod(AutoFillMethod, visibility);
            var hasNameList = method != null && typeof(IEnumerable<string>).IsAssignableFrom(method.ReturnType);

            return hasNameList ? method : null;
        }

        /// <summary>
        /// Narrows a combined input to the keys that belong to a shape:
        /// the exact key if there is one, else the same side.
        /// </summary>
        public static IEnumerable<string> KeysFor(SourceDirection direction, string shape)
        {
            var exact = direction.Keys.Where(key => Clean(key) == Clean(shape)).ToArray();

            if (exact.Length > 0) return exact;

            var side = SideOf(shape);

            if (side == null) return direction.Keys;

            var sameSide = direction.Keys.Where(key => key.EndsWith(side, StringComparison.Ordinal)).ToArray();

            return sameSide.Length > 0 ? sameSide : direction.Keys;
        }

        /// <summary>Left, Right, or null for shapes that belong to both sides.</summary>
        private static string SideOf(string shape)
        {
            var cleanShape = Clean(shape);

            // SRanipal names the eye first: Eye_Left_Right is the left eye that looks right
            var eye = Sides.FirstOrDefault(side => cleanShape.StartsWith("eye" + side.ToLowerInvariant(), StringComparison.Ordinal));

            return eye ?? Sides.FirstOrDefault(side => shape.EndsWith(side, StringComparison.OrdinalIgnoreCase));
        }
    }
}
