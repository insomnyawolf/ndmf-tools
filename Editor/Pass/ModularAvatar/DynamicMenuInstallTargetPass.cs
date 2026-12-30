using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf;
using UnityEngine;
using MenuInstallTarget = ModularAvatarReflection.ModularAvatarMenuInstallTarget;

public class DynamicMenuInstallTargetPass : PassCore<DynamicMenuInstallTargetPass>
{
    protected override void Main(BuildContext context)
    {
        foreach (var component in GetComponentsInChildren<DynamicMenuInstallTarget>())
        {
            ProcessOne(component);

            Object.DestroyImmediate(component);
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

        if (!target.TryGetComponent<ModularAvatarMenuInstaller>(out var menuToInstall)) return;

        if (!component.TryGetComponent(MenuInstallTarget.Type, out var installTarget))
        {
            // If the target doesn't exist we can create it as we have all we need
            installTarget = component.gameObject.AddComponent(MenuInstallTarget.Type);
        }

        MenuInstallTarget.InstallerField.SetValue(installTarget, menuToInstall);
    }
}
