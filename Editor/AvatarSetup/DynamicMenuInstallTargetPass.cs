using Inso.Core;
using nadena.dev.modular_avatar.core;
using nadena.dev.modular_avatar.core.menu;
using nadena.dev.ndmf;
using UnityEngine;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace Inso.AvatarSetup
{
    /// <summary>
    /// Modular Avatar builds the menu later and reads the components prepared here.
    /// They are deleted with the rest of ours at the end of the build.
    /// </summary>
    internal sealed class DynamicMenuInstallTargetPass : PassCore<DynamicMenuInstallTargetPass>
    {
        protected override void Main(BuildContext context)
        {
            foreach (var component in GetComponentsInChildren<DynamicMenuInstallTarget>())
            {
                ProcessOne(component);
            }
        }

        private static void ProcessOne(DynamicMenuInstallTarget component)
        {
            var target = component.Target;

            if (target == null)
            {
                MissingTargetWarning.Report(component);
                return;
            }

            if (!target.TryGetComponent<ModularAvatarMenuInstaller>(out var installer)) return;

            RemoveOtherInstallTargets(component);
            RemoveFromUsualPlace(installer);
            component.Installer = installer;
        }

        /// <summary>
        /// Modular Avatar only reads the first menu source of each object, and it has to be ours.
        /// </summary>
        private static void RemoveOtherInstallTargets(DynamicMenuInstallTarget component)
        {
            foreach (var source in component.GetComponents<MenuSourceComponent>())
            {
                // The install target of Modular Avatar isn't public,
                // the menu group is the only other kind
                if (source is ModularAvatarMenuGroup) continue;

                Object.DestroyImmediate(source);
            }
        }

        /// <summary>
        /// Sends the installer to a menu that nobody opens, otherwise its controls would show up twice.
        /// Disabling it instead would stop Modular Avatar from renaming its parameters.
        /// </summary>
        private static void RemoveFromUsualPlace(ModularAvatarMenuInstaller installer)
        {
            installer.installTargetMenu = ScriptableObject.CreateInstance<VRCExpressionsMenu>();
        }
    }
}
