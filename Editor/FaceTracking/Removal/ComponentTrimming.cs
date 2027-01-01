using System.Collections.Generic;
using System.Linq;
using Inso.AvatarCommon;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Cuts down the menus and parameter lists on a component that stays in the build.
    /// </summary>
    internal static class ComponentTrimming
    {
        /// <summary>
        /// Whether a component has menus or parameters that something in the build still uses.
        /// </summary>
        public static bool HoldsNeeded(Component component, ICollection<string> needed)
        {
            using var data = new SerializedObject(component);

            foreach (var property in SerializedData.ObjectProperties(data))
            {
                switch (property.objectReferenceValue)
                {
                    case VRCExpressionsMenu menu when MenuParameters.Uses(menu, needed): return true;
                    case VRCExpressionParameters list when MenuParameters.Uses(list, needed): return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Only takes out what the old setup used, because the rest can belong to a mod.
        /// Only call this on the build copy.
        /// </summary>
        public static void TrimOld(Component component, ParameterCleanupRules rules)
        {
            var staying = ParametersOf(component).Where(parameter => !rules.IsUnused(parameter, isHome: false));

            Trim(component, new HashSet<string>(staying));
        }

        /// <summary>Every parameter that its menus and parameter lists name.</summary>
        private static HashSet<string> ParametersOf(Component component)
        {
            using var data = new SerializedObject(component);

            var names = new HashSet<string>();

            foreach (var property in SerializedData.ObjectProperties(data))
            {
                switch (property.objectReferenceValue)
                {
                    case VRCExpressionsMenu menu:
                        names.UnionWith(MenuParameters.AllOf(menu));
                        break;

                    case VRCExpressionParameters list:
                        names.UnionWith(MenuParameters.AllOf(list));
                        break;
                }
            }

            return names;
        }

        /// <summary>Only call this on the build copy.</summary>
        public static void Trim(Component component, ICollection<string> needed)
        {
            using var data = new SerializedObject(component);

            // VRCFury stops the build when a menu names a parameter that is not declared,
            // so keep all that are still named
            var named = new HashSet<string>(needed);

            var emptyMenus = TrimMenus(data, needed, named);

            TrimLists(data, named);
            RemoveMenuEntries(data, emptyMenus);

            data.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Returns where the menus are that have nothing left.</summary>
        /// <param name="named">gets the parameters that the trimmed menus still use.</param>
        private static List<string> TrimMenus(SerializedObject data, ICollection<string> needed, HashSet<string> named)
        {
            var emptyMenus = new List<string>();

            foreach (var property in SerializedData.ObjectProperties(data))
            {
                if (!(property.objectReferenceValue is VRCExpressionsMenu menu)) continue;

                var trimmed = MenuParameters.Trim(menu, needed);

                named.UnionWith(MenuParameters.AllOf(trimmed));
                property.objectReferenceValue = trimmed;

                if (trimmed.controls.Count == 0)
                {
                    emptyMenus.Add(property.propertyPath);
                }
            }

            return emptyMenus;
        }

        private static void TrimLists(SerializedObject data, HashSet<string> named)
        {
            foreach (var property in SerializedData.ObjectProperties(data))
            {
                if (!(property.objectReferenceValue is VRCExpressionParameters list)) continue;

                property.objectReferenceValue = MenuParameters.Trim(list, named);
            }
        }

        /// <summary>VRCFury would add an empty folder for a menu without entries.</summary>
        private static void RemoveMenuEntries(SerializedObject data, List<string> emptyMenus)
        {
            // The last one goes first, because deleting moves the ones after it
            for (var i = emptyMenus.Count - 1; i >= 0; i--)
            {
                var entry = VrcFuryComponents.MenuEntryPath.Match(emptyMenus[i]);

                if (!entry.Success) continue;

                var list = SerializedData.Find(data, entry.Groups[1].Value);

                list.DeleteArrayElementAtIndex(int.Parse(entry.Groups[2].Value));
            }
        }
    }
}
