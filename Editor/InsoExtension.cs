using nadena.dev.ndmf;
using nadena.dev.ndmf.animator;
using System;

[DependsOnContext(typeof(VirtualControllerContext))]
public sealed class InsoExtension : IExtensionContext
{
    internal AnimatorConfig AnimatorConfig;
    internal PluginConfig PluginConfig;

    public void OnActivate(BuildContext context)
    {
        var avatar = context.AvatarRootObject;
        var configs = avatar.GetComponentsInChildren<InsoConfig>(includeInactive: true);

        if (configs.Length > 1)
        {
            throw new InvalidOperationException($"'{avatar.name}' has {configs.Length} {nameof(InsoConfig)} components. Only one is allowed.");
        }

        if (configs.Length == 0)
        {
            AnimatorConfig = new AnimatorConfig();
            PluginConfig = new PluginConfig();
            return;
        }

        AnimatorConfig = configs[0].AnimatorConfig;
        PluginConfig = configs[0].PluginConfig;
    }

    public void OnDeactivate(BuildContext context) { }
}
