using System.Collections.Generic;
using System.Linq;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace Inso.AvatarCommon
{
    internal static class MenuParameters
    {
        public static List<string> Of(VRCExpressionsMenu.Control control)
        {
            var parameters = new List<VRCExpressionsMenu.Control.Parameter>();

            if (control.subParameters != null)
            {
                parameters.AddRange(control.subParameters);
            }

            parameters.Add(control.parameter);

            return parameters
                .Where(parameter => !string.IsNullOrEmpty(parameter?.name))
                .Select(parameter => parameter.name)
                .ToList();
        }

        /// <summary>Every entry of a menu and its submenus. The menu can be null.</summary>
        public static IEnumerable<VRCExpressionsMenu.Control> Controls(VRCExpressionsMenu menu) =>
            Controls(menu, new HashSet<VRCExpressionsMenu>());

        /// <param name="seen">
        /// menus that were already read.
        /// Menus can contain themselves, and that must not go on forever.
        /// </param>
        private static IEnumerable<VRCExpressionsMenu.Control> Controls(VRCExpressionsMenu menu, HashSet<VRCExpressionsMenu> seen)
        {
            if (menu == null || !seen.Add(menu)) yield break;

            foreach (var control in menu.controls)
            {
                yield return control;

                if (!HasSubMenu(control)) continue;

                foreach (var nested in Controls(control.subMenu, seen))
                {
                    yield return nested;
                }
            }
        }

        /// <summary>Every parameter that a menu and its submenus use.</summary>
        public static IEnumerable<string> AllOf(VRCExpressionsMenu menu) => Controls(menu).SelectMany(Of);

        public static IEnumerable<string> AllOf(VRCExpressionParameters list)
        {
            return list.parameters
                .Select(parameter => parameter?.name)
                .Where(name => !string.IsNullOrEmpty(name));
        }

        /// <summary>Whether a trimmed copy would have anything left. Makes no copies.</summary>
        public static bool Uses(VRCExpressionsMenu menu, ICollection<string> needed) =>
            Controls(menu).Any(control => !IsSubMenu(control) && Of(control).Any(needed.Contains));

        public static bool Uses(VRCExpressionParameters list, ICollection<string> needed) =>
            list.parameters.Any(parameter => parameter != null && needed.Contains(parameter.name));

        /// <summary>Copy of a menu with only the entries whose parameter is still used.</summary>
        public static VRCExpressionsMenu Trim(VRCExpressionsMenu menu, ICollection<string> needed) =>
            Trim(menu, needed, new HashSet<VRCExpressionsMenu>());

        /// <param name="parents">
        /// the menus around this one.
        /// Menus can contain themselves, and that must not go on forever.
        /// </param>
        private static VRCExpressionsMenu Trim(VRCExpressionsMenu menu, ICollection<string> needed, HashSet<VRCExpressionsMenu> parents)
        {
            var copy = AssetCopy.Of(menu);

            parents.Add(menu);

            // When a menu contains itself, Unity makes the copy contain the copy
            parents.Add(copy);

            var hasUsefulEntry = false;

            foreach (var control in copy.controls.ToList())
            {
                if (IsSubMenu(control))
                {
                    control.subMenu = TrimSubMenu(control.subMenu, needed, parents);
                }

                var isLabel = !IsSubMenu(control) && Of(control).Count == 0;

                if (IsUseful(control, needed))
                {
                    hasUsefulEntry = true;
                }
                else if (!isLabel)
                {
                    copy.controls.Remove(control);
                }
            }

            parents.Remove(menu);
            parents.Remove(copy);

            // Otherwise only labels are left
            if (!hasUsefulEntry)
            {
                copy.controls.Clear();
            }

            return copy;
        }

        private static VRCExpressionsMenu TrimSubMenu(VRCExpressionsMenu menu, ICollection<string> needed, HashSet<VRCExpressionsMenu> parents)
        {
            if (menu == null || parents.Contains(menu)) return null;

            return Trim(menu, needed, parents);
        }

        private static bool IsUseful(VRCExpressionsMenu.Control control, ICollection<string> needed)
        {
            if (IsSubMenu(control)) return control.subMenu != null && control.subMenu.controls.Count > 0;

            return Of(control).Any(needed.Contains);
        }

        /// <summary>Copy of a parameter list with only the ones that are still used.</summary>
        public static VRCExpressionParameters Trim(VRCExpressionParameters list, ICollection<string> needed)
        {
            var copy = AssetCopy.Of(list);

            copy.parameters = copy.parameters
                .Where(parameter => parameter != null && needed.Contains(parameter.name))
                .ToArray();

            return copy;
        }

        public static bool IsSubMenu(VRCExpressionsMenu.Control control) =>
            control.type == VRCExpressionsMenu.Control.ControlType.SubMenu;

        /// <summary>
        /// Whether an entry opens a menu file.
        /// Other entries can still hold one from before their type was changed.
        /// </summary>
        public static bool HasSubMenu(VRCExpressionsMenu.Control control) => IsSubMenu(control) && control.subMenu != null;
    }
}
