using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Inso.AvatarCommon;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.ScriptableObjects;
using Object = UnityEngine.Object;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Reads VRCFury components. Their types are internal,
    /// so this goes through the serialized data.
    /// </summary>
    internal static class VrcFuryComponents
    {
        private const string Namespace = "VF.";

        private const string ComponentType = "VF.Model.VRCFury";
        private const string FullControllerSuffix = ".FullController";

        /// <summary>Where components from old VRCFury versions keep their features.</summary>
        public const string FeatureList = "config.features";

        // The current feature of a component
        private const string Content = "content";

        // The menus and parameter lists of a Full Controller,
        // and the field of each entry that holds the file
        private const string MenuList = "menus";
        private const string MenuField = "menu";
        private const string ParameterList = "prms";
        private const string ParameterField = "parameters";

        /// <summary>Finds the list and the number of a menu in a property path.</summary>
        public static readonly Regex MenuEntryPath = new($@"^(.*\b{MenuList})\.Array\.data\[(\d+)\]");

        // VRCFury wraps every file in an object that keeps the reference here
        private const string FileReference = ".objRef";

        private const string EyeRotationSetting = "disableAvatarDescriptorEyeBoneRotation";

        private const int NoFeature = -1;

        // Settings of a Full Controller that do something besides adding menus and parameters
        private static readonly string[] OtherSettings =
        {
            "controllers", "smoothedPrms", "injectParams",
            "faceTrackingMeshes", "faceTrackingBlendshapeSets", "faceTrackingParameterBehaviors",
            "toggleParam", "injectSpsDepthParam", "injectSpsVelocityParam"
        };

        public static bool IsVrcFury(Component component) => (component.GetType().FullName ?? "").StartsWith(Namespace, StringComparison.Ordinal);

        /// <summary>
        /// Components from old VRCFury versions can hold several features.
        /// Which ones use the given properties, or null when there is nothing else
        /// in the component.
        /// </summary>
        public static List<int> FeaturesToRemove(Component component, IEnumerable<string> paths)
        {
            using var data = new SerializedObject(component);

            var features = data.FindProperty(FeatureList);

            // Only old versions of VRCFury have this list
            if (features == null || !features.isArray) return null;

            var found = paths.Select(path => FeatureOf(path, features)).Distinct().ToList();

            if (found.Contains(NoFeature)) return null;

            var hasCurrentFeature = data.FindProperty(Content)?.managedReferenceValue != null;
            var hasOtherFeatures = hasCurrentFeature || found.Count < features.arraySize;

            return hasOtherFeatures ? found : null;
        }

        /// <summary>The number of the feature that a property is in, or NoFeature.</summary>
        private static int FeatureOf(string path, SerializedProperty features)
        {
            for (var i = 0; i < features.arraySize; i++)
            {
                var feature = features.GetArrayElementAtIndex(i);

                // Unity names what is inside a feature after the feature's id,
                // or after its place in the list
                if (path.StartsWith($"managedReferences[{feature.managedReferenceId}].", StringComparison.Ordinal)) return i;
                if (path.StartsWith(feature.propertyPath + ".", StringComparison.Ordinal)) return i;
            }

            return NoFeature;
        }

        /// <summary>
        /// The parameters of a VRCFury component that only adds menus and parameters,
        /// or null for any other component.
        /// </summary>
        public static HashSet<string> MenuOnlyParameters(MonoBehaviour component)
        {
            if (component.GetType().FullName != ComponentType) return null;

            using var data = new SerializedObject(component);

            var content = data.FindProperty(Content);

            if (content == null || !content.managedReferenceFullTypename.EndsWith(FullControllerSuffix, StringComparison.Ordinal)) return null;
            if (data.FindProperty(FeatureList)?.arraySize > 0) return null;
            if (DoesMore(content)) return null;

            var menus = Files(content, MenuList, MenuField);
            var lists = Files(content, ParameterList, ParameterField);

            // A file that could not be read may be about something else
            if (menus.Concat(lists).Any(file => file == null)) return null;

            var names = NamesIn(menus, lists);

            return names.Count > 0 ? names : null;
        }

        private static HashSet<string> NamesIn(List<Object> menus, List<Object> lists)
        {
            var names = new HashSet<string>();

            foreach (var menu in menus.OfType<VRCExpressionsMenu>())
            {
                names.UnionWith(MenuParameters.AllOf(menu));
            }

            foreach (var list in lists.OfType<VRCExpressionParameters>())
            {
                names.UnionWith(MenuParameters.AllOf(list));
            }

            return names;
        }

        private static bool DoesMore(SerializedProperty content)
        {
            // Texts have a size too, which is 0 when they are empty
            if (OtherSettings.Any(setting => SizeOf(content, setting) > 0)) return true;

            return content.FindPropertyRelative(EyeRotationSetting)?.boolValue == true;
        }

        private static List<Object> Files(SerializedProperty content, string list, string field)
        {
            var files = new List<Object>();

            for (var i = 0; i < SizeOf(content, list); i++)
            {
                var entry = content.FindPropertyRelative(list).GetArrayElementAtIndex(i);

                files.Add(entry.FindPropertyRelative(field + FileReference)?.objectReferenceValue);
            }

            return files;
        }

        private static int SizeOf(SerializedProperty content, string list) => content.FindPropertyRelative(list)?.arraySize ?? 0;
    }
}
