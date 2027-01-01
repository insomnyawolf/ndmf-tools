using Inso.Core;
using nadena.dev.modular_avatar.core;
using nadena.dev.modular_avatar.core.menu;
using UnityEngine;

namespace Inso.AvatarSetup
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Inso Tools/Dynamic Menu Install Target")]
    [InsoHeader("Dynamic Menu Install Target", Description = "Puts the menu of another installer here, found by bone or path")]
    [InsoExperimental]
    [HelpURL("")]
    public class DynamicMenuInstallTarget : BoneReferenceComponent, MenuSource
    {
        /// <summary>Only set while building, once the target was found.</summary>
        public ModularAvatarMenuInstaller Installer { get; set; }

        /// <summary>Modular Avatar calls it to know what to show at this place of the menu.</summary>
        public void Visit(NodeContext context)
        {
            // Modular Avatar's menu preview also calls this in the scene,
            // where there is no installer yet
            if (Installer == null) return;

            context.PushNode(Installer);
        }
    }
}
