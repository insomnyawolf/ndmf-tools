using nadena.dev.ndmf;
using System;
using System.Linq;
using System.Reflection;

[assembly: ExportsPlugin(typeof(InsoPlugin))]
public class InsoPlugin : Plugin<InsoPlugin>
{
    public override string DisplayName => nameof(InsoPlugin);

    private const string ModularAvatarName = "nadena.dev.modular-avatar";

    protected override void Configure()
    {
        InPhase(BuildPhase.Transforming).WithRequiredExtension(typeof(InsoExtension), s =>
            s
            .BeforePlugin(ModularAvatarName)
            .Run(PlaceAtViewpointPass.Instance)
            .Then
            .Run(MoveComponentsToPass.Instance)
            .Then
            .Run(DynamicMenuInstallTargetPass.Instance)
            );

        InPhase(BuildPhase.Optimizing).WithRequiredExtension(typeof(InsoExtension), s =>
            s
            .BeforePlugin(ModularAvatarName)
            .Run(DeleteUnreachableStates.Instance)
            .Then
            .Run(ForceNoLoopOneFrameAnimation.Instance)
            .Then
            .Run(DeleteUselessBindings.Instance)
            .Then
            .Run(DeduplicateEmptyAnimations.Instance)
            .Then
            .Run(DeleteCombinerBypassStates.Instance)
            .Then
            .Run(ClearEmptyLayers.Instance)
            .Then
            .Run(CleanupRemainingUnprocessedComponents.Instance)
            );
    }
}

public static class MaHelpers
{
    public static string GetClassFullName(this Type type, string name)
    {
        var asm = Assembly.GetAssembly(type);

        var types = asm.GetTypes();

        foreach (var t in types)
        {
            if (t.Name == name)
            {
                return t.FullName;
            }
        }

        throw new Exception($"Class {name} not found in assembly {asm.FullName}");
    }

    public static string GetAllClassFullName(this Type type)
    {
        var asm = Assembly.GetAssembly(type);

        var types = asm.GetTypes().Select(i=> i.FullName);

        var allNames = string.Join("\n", types);

        return allNames;
    }
}