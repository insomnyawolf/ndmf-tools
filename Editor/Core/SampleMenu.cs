using System;
using System.Linq;
using System.Reflection;
using nadena.dev.ndmf.runtime;
using UnityEditor;
using UnityEngine;

namespace Inso.Core
{
    /// <summary>
    /// Adds one of each of our components to an avatar, so people can look at them and try their options.
    /// </summary>
    internal static class SampleMenu
    {
        private const string MenuPath = "Tools/Inso Tools/Create Samples";
        private const string SamplesName = "Inso Tools Samples";

        /// <summary>Builds leave out the objects with this tag, so the samples don't change the avatar.</summary>
        private const string EditorOnlyTag = "EditorOnly";

        [MenuItem(MenuPath, isValidateFunction: true)]
        private static bool CanCreate() => FindSelectedAvatar() != null;

        [MenuItem(MenuPath)]
        private static void Create()
        {
            var samples = CreateSamples(FindSelectedAvatar());

            Undo.RegisterCreatedObjectUndo(samples, "Create Inso Tools samples");
            Selection.activeGameObject = samples;
            EditorGUIUtility.PingObject(samples);
        }

        private static Transform FindSelectedAvatar()
        {
            var selected = Selection.activeTransform;

            return selected == null ? null : RuntimeUtil.FindAvatarInParents(selected);
        }

        private static GameObject CreateSamples(Transform avatar)
        {
            var samples = CreateChild(SamplesName, avatar);

            samples.tag = EditorOnlyTag;

            var toolTypes = TypeCache.GetTypesDerivedFrom<InsoComponentBase>()
                .Where(toolType => !toolType.IsAbstract)
                .OrderBy(FindTitle);

            foreach (var toolType in toolTypes)
            {
                var sample = CreateChild(FindTitle(toolType), samples.transform);

                sample.AddComponent(toolType);
            }

            return samples;
        }

        private static GameObject CreateChild(string name, Transform parent)
        {
            var child = new GameObject(name);

            child.transform.SetParent(parent, worldPositionStays: false);
            GameObjectUtility.EnsureUniqueNameForSibling(child);

            return child;
        }

        private static string FindTitle(Type toolType)
        {
            var header = toolType.GetCustomAttribute<InsoHeaderAttribute>();

            return header == null ? ObjectNames.NicifyVariableName(toolType.Name) : header.Title;
        }
    }
}
