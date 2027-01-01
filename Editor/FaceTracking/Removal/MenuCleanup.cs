using System.Collections.Generic;
using System.Linq;
using Inso.AvatarCommon;
using nadena.dev.modular_avatar.core;
using nadena.dev.modular_avatar.core.menu;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Removes menu entries and parameters that only the old face tracking setup used,
    /// wherever they are on the avatar.
    /// MenuFileCleanup takes care of what is inside VRChat's own menu files.
    /// Only use this on the build copy.
    /// </summary>
    internal sealed class MenuCleanup
    {
        private readonly VRCAvatarDescriptor Avatar;
        private readonly RemovalSteps Steps;
        private readonly ParameterCleanupRules Rules;
        private readonly ModularAvatarMenuInstaller[] Installers;
        private readonly MenuFileCleanup Files;

        // Objects that lost a menu entry below them
        private readonly HashSet<Transform> Emptied = new();

        private readonly HashSet<string> RemovedParameters = new();
        private int RemovedItems;

        public MenuCleanup(VRCAvatarDescriptor avatar, RemovalSteps steps)
        {
            Avatar = avatar;
            Steps = steps;
            Rules = steps.Rules;
            Installers = avatar.GetComponentsInChildren<ModularAvatarMenuInstaller>(true);
            Files = new MenuFileCleanup(Rules, Installers);
        }

        public void Run()
        {
            var vrcFuryMenus = FindVrcFuryMenus();

            AddMentions(vrcFuryMenus.Keys);
            RemoveOldVrcFuryMenus(vrcFuryMenus);
            CleanMenus();
            CleanParameters();
            ReportRemovals();
        }

        /// <summary>Notes the parameters that components name.</summary>
        /// <param name="undecided">the ones that may still be removed.</param>
        private void AddMentions(ICollection<MonoBehaviour> undecided)
        {
            foreach (var component in AvatarSearch.ComponentsInBuild<MonoBehaviour>(Avatar.gameObject))
            {
                if (undecided.Contains(component)) continue;

                Rules.AddMentions(component);
            }
        }

        private void ReportRemovals()
        {
            var removedEntries = RemovedItems + Files.RemovedEntries;

            if (removedEntries > 0)
            {
                Steps.Notes.Add($"{removedEntries} unused menu entries");
            }

            if (RemovedParameters.Count == 0) return;

            var names = string.Join(", ", RemovedParameters.OrderBy(name => name));

            Steps.Notes.Add($"{RemovedParameters.Count} unused parameters: {names}");
        }

        #region VRCFury

        /// <summary>
        /// The components that only add menus and parameters, with their parameters.
        /// </summary>
        private Dictionary<MonoBehaviour, HashSet<string>> FindVrcFuryMenus()
        {
            var menuOnly = new Dictionary<MonoBehaviour, HashSet<string>>();

            foreach (var component in AvatarSearch.ComponentsInBuild<MonoBehaviour>(Avatar.gameObject))
            {
                var parameters = VrcFuryComponents.MenuOnlyParameters(component);

                if (parameters != null)
                {
                    menuOnly[component] = parameters;
                }
            }

            return menuOnly;
        }

        private void RemoveOldVrcFuryMenus(Dictionary<MonoBehaviour, HashSet<string>> menuOnly)
        {
            var old = menuOnly
                .Where(menu => menu.Value.All(parameter => Rules.IsUnused(parameter, isHome: false)))
                .Select(menu => menu.Key)
                .ToList();

            foreach (var staying in menuOnly.Keys.Except(old))
            {
                Rules.AddMentions(staying);
            }

            foreach (var component in old)
            {
                Steps.Notes.Add($"old menu (on {component.name})");
                Object.DestroyImmediate(component);
            }
        }

        #endregion

        #region Modular Avatar

        private void CleanMenus()
        {
            // The menus that are added to others go first,
            // because an empty menu has to stay while something is added to it
            CleanInstallers(hasTarget: true);
            CleanItems();
            CleanInstallers(hasTarget: false);
            RedirectTargets();
        }

        /// <param name="hasTarget">
        /// whether to clean the ones that are added to another menu,
        /// or the ones that are not.
        /// </param>
        private void CleanInstallers(bool hasTarget)
        {
            foreach (var installer in Installers)
            {
                if (installer == null) continue;

                var isAddedToMenu = installer.installTargetMenu != null;

                if (isAddedToMenu == hasTarget)
                {
                    CleanInstaller(installer);
                }
            }
        }

        private void CleanItems()
        {
            // The deepest items go first, so that a submenu is empty by the time it is checked
            var items = Avatar.GetComponentsInChildren<ModularAvatarMenuItem>(true).OrderByDescending(item => Depth(item.transform));

            foreach (var item in items.ToList())
            {
                CleanItem(item);
            }
        }

        /// <summary>
        /// Menus that other installers add to may have been replaced by a shorter copy.
        /// </summary>
        private void RedirectTargets()
        {
            foreach (var installer in Installers)
            {
                if (installer == null || installer.installTargetMenu == null) continue;

                installer.installTargetMenu = Files.Current(installer.installTargetMenu);
            }
        }

        private static int Depth(Transform transform)
        {
            var depth = 0;

            for (var current = transform; current != null; current = current.parent)
            {
                depth++;
            }

            return depth;
        }

        private void CleanInstaller(ModularAvatarMenuInstaller installer)
        {
            var original = installer.menuToAppend;

            // Modular Avatar ignores this menu when the object has a menu item or group
            if (original == null || installer.GetComponent<MenuSource>() != null) return;

            var menu = Files.Clean(original, Steps.Homes.Contains(installer.gameObject));

            if (Files.BecameEmpty(original, menu))
            {
                Object.DestroyImmediate(installer);
            }
            else
            {
                installer.menuToAppend = menu;
            }
        }

        private void CleanItem(ModularAvatarMenuItem item)
        {
            var control = item.Control;

            if (control == null) return;

            // Items that switch Modular Avatar's own toggles need no animator to be useful
            if (item.GetComponentInChildren<ReactiveComponent>(true) != null) return;

            if (!MenuParameters.IsSubMenu(control))
            {
                CleanEntry(item);
            }
            else if (item.MenuSource == SubmenuSource.MenuAsset)
            {
                CleanAssetSubMenu(item);
            }
            else
            {
                CleanObjectSubMenu(item);
            }
        }

        /// <summary>A button, toggle or puppet.</summary>
        private void CleanEntry(ModularAvatarMenuItem item)
        {
            if (Rules.IsUnused(item.Control, isHome: false))
            {
                RemoveItem(item);
            }
        }

        private void CleanAssetSubMenu(ModularAvatarMenuItem item)
        {
            var original = item.Control.subMenu;

            if (original == null) return;

            var menu = Files.Clean(original, isHome: false);

            item.Control.subMenu = menu;

            if (Files.BecameEmpty(original, menu))
            {
                RemoveItem(item);
            }
        }

        /// <summary>
        /// A submenu that is made of the objects below it, or below another object.
        /// </summary>
        private void CleanObjectSubMenu(ModularAvatarMenuItem item)
        {
            var other = item.menuSource_otherObjectChildren;
            var source = other != null ? other.transform : item.transform;

            if (!Emptied.Contains(source)) return;

            var hasEntries = source.Cast<Transform>().Any(child => child.GetComponent<MenuSource>() != null);

            if (!hasEntries)
            {
                RemoveItem(item);
            }
        }

        private void RemoveItem(ModularAvatarMenuItem item)
        {
            var gameObject = item.gameObject;

            RemovedItems++;
            Emptied.Add(item.transform.parent);

            Object.DestroyImmediate(item);

            // Its installer has nothing left to add, unless the object also has a menu group
            if (gameObject.TryGetComponent<ModularAvatarMenuInstaller>(out var installer)
                && gameObject.GetComponent<ModularAvatarMenuGroup>() == null)
            {
                Object.DestroyImmediate(installer);
            }
        }

        private void CleanParameters()
        {
            foreach (var list in Avatar.GetComponentsInChildren<ModularAvatarParameters>(true))
            {
                var isHome = Steps.Homes.Contains(list.gameObject);

                bool IsLeftOver(ParameterConfig parameter) =>
                    ParameterCleanupRules.IsPlain(parameter) && Rules.IsUnused(parameter.nameOrPrefix, isHome);

                RemovedParameters.UnionWith(list.parameters.Where(IsLeftOver).Select(parameter => parameter.nameOrPrefix));
                list.parameters.RemoveAll(IsLeftOver);
            }
        }

        #endregion
    }
}
