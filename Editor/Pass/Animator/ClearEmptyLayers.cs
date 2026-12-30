using nadena.dev.ndmf.animator;
using System.Linq;

public class ClearEmptyLayers : AllControllersPassAbstract<ClearEmptyLayers>
{
    private const string ModularAvatarDummyLayer = "Modular Avatar: MMD Dummy";

    protected override bool IsEnabled(AnimatorConfig config) => config.ClearEmptyLayersAgressive;

    protected override void ProcessController(VirtualAnimatorController controller)
    {
        controller.RemoveLayers(IsEmptyLayer);
    }

    private static bool IsEmptyLayer(VirtualLayer layer)
    {
        // Hands position breaks when this is not present
        // Honestly i don't know why
        if (layer.OriginalPhysicalLayerIndex == 0) return false;

        // I don't know how to handle this case better
        if (layer.Name == ModularAvatarDummyLayer) return false;

        if (layer.AvatarMask != null) return false;

        return !layer.StateMachine.AllReachableNodes().Any(DoesNodeDoSomething);
    }

    private static bool DoesNodeDoSomething(VirtualNode node)
    {
        return node switch
        {
            VirtualState state => state.Behaviours.Count > 0,
            VirtualClip clip => HasKeyframes(clip),
            _ => false,
        };
    }
}
