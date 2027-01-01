using System.Collections.Generic;
using System.Linq;
using Inso.AvatarCommon;
using nadena.dev.modular_avatar.core;
using UnityEngine;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Makes shorter copies of menu files that have unused entries.
    /// The files themselves are not changed.
    /// </summary>
    internal sealed class MenuFileCleanup
    {
        private readonly ParameterCleanupRules Rules;
        private readonly ModularAvatarMenuInstaller[] Installers;

        // Shorter versions of menus that had unused entries
        private readonly Dictionary<VRCExpressionsMenu, VRCExpressionsMenu> Copies = new();

        /// <param name="installers">
        /// all of the avatar's, to know which menus others are added to.
        /// </param>
        public MenuFileCleanup(ParameterCleanupRules rules, ModularAvatarMenuInstaller[] installers)
        {
            Rules = rules;
            Installers = installers;
        }

        public int RemovedEntries { get; private set; }

        /// <summary>
        /// The shorter version of a menu if there is one, otherwise the menu itself.
        /// </summary>
        public VRCExpressionsMenu Current(VRCExpressionsMenu menu) => Copies.TryGetValue(menu, out var copy) ? copy : menu;

        /// <summary>
        /// Whether cleaning left nothing in a menu.
        /// Menus that were empty before stay, and so do those that others are added to.
        /// </summary>
        public bool BecameEmpty(VRCExpressionsMenu original, VRCExpressionsMenu cleaned)
        {
            return cleaned != original && cleaned.controls.Count == 0 && !IsTarget(original);
        }

        /// <summary>
        /// The menu itself when nothing in it is unused, otherwise a shorter copy.
        /// </summary>
        public VRCExpressionsMenu Clean(VRCExpressionsMenu menu, bool isHome) => Clean(menu, isHome, new HashSet<VRCExpressionsMenu>());

        /// <param name="parents">
        /// the menus around this one.
        /// Menus can contain themselves, and that must not go on forever.
        /// </param>
        private VRCExpressionsMenu Clean(VRCExpressionsMenu menu, bool isHome, HashSet<VRCExpressionsMenu> parents)
        {
            if (Copies.TryGetValue(menu, out var known)) return known;
            if (!parents.Add(menu)) return menu;

            var copy = AssetCopy.Of(menu);

            // When a menu contains itself, Unity makes the copy contain the copy
            parents.Add(copy);

            var kept = CleanControls(copy, isHome, parents, out var hasChanged);

            parents.Remove(menu);
            parents.Remove(copy);

            if (!hasChanged)
            {
                Object.DestroyImmediate(copy);
                return menu;
            }

            // A menu that contains itself is checked for useful entries below,
            // so the removed ones have to be gone
            copy.controls = kept;
            copy.controls = WithoutLabels(kept);
            Copies[menu] = copy;

            return copy;
        }

        /// <summary>Cleans the submenus of a copy and returns the entries that stay.</summary>
        /// <param name="hasChanged">whether it differs from the original.</param>
        private List<VRCExpressionsMenu.Control> CleanControls(VRCExpressionsMenu copy, bool isHome,
            HashSet<VRCExpressionsMenu> parents, out bool hasChanged)
        {
            var kept = new List<VRCExpressionsMenu.Control>();

            hasChanged = false;

            foreach (var control in copy.controls)
            {
                var originalSubMenu = control.subMenu;
                var isKept = CleanControl(control, isHome, parents);

                if (isKept)
                {
                    kept.Add(control);
                }

                if (!isKept || control.subMenu != originalSubMenu)
                {
                    hasChanged = true;
                }
            }

            return kept;
        }

        /// <summary>Cleans the submenu of an entry. Returns whether the entry stays.</summary>
        private bool CleanControl(VRCExpressionsMenu.Control control, bool isHome, HashSet<VRCExpressionsMenu> parents)
        {
            if (MenuParameters.HasSubMenu(control))
            {
                var original = control.subMenu;

                control.subMenu = Clean(original, isHome, parents);

                return !BecameEmpty(original, control.subMenu);
            }

            var isUnused = Rules.IsUnused(control, isHome);

            if (isUnused)
            {
                RemovedEntries++;
            }

            return !isUnused;
        }

        /// <summary>
        /// Leaves out what is no longer useful once the settings around it are gone.
        /// </summary>
        private List<VRCExpressionsMenu.Control> WithoutLabels(List<VRCExpressionsMenu.Control> controls)
        {
            // Help pages next to removed settings are about the old setup
            var useful = controls.Where(control => !MenuParameters.HasSubMenu(control) || DoesSomething(control.subMenu)).ToList();

            RemovedEntries += controls.Count - useful.Count;

            // Without any entry that does something, only labels are left
            var isUseful = useful.Any(control => MenuParameters.HasSubMenu(control) || MenuParameters.Of(control).Count > 0);

            return isUseful ? useful : new List<VRCExpressionsMenu.Control>();
        }

        /// <summary>Whether a menu that stays in the build is added to this one.</summary>
        private bool IsTarget(VRCExpressionsMenu menu)
        {
            return Installers.Any(installer =>
                installer != null
                && installer.enabled
                && installer.installTargetMenu == menu
                && !AvatarSearch.IsLeftOut(installer));
        }

        private bool DoesSomething(VRCExpressionsMenu menu) => DoesSomething(menu, new HashSet<VRCExpressionsMenu>());

        private bool DoesSomething(VRCExpressionsMenu menu, HashSet<VRCExpressionsMenu> seen)
        {
            if (!seen.Add(menu)) return false;
            if (IsTarget(menu)) return true;

            // It can also be the shorter version of a menu that others are added to
            if (Copies.Any(copy => copy.Value == menu && IsTarget(copy.Key))) return true;

            return menu.controls.Any(control =>
                MenuParameters.Of(control).Count > 0
                || (MenuParameters.HasSubMenu(control) && DoesSomething(control.subMenu, seen)));
        }
    }
}
