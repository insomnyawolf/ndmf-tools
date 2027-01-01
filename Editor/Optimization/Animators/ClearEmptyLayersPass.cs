using System.Linq;
using nadena.dev.ndmf.animator;

namespace Inso.Optimization
{
    internal sealed class ClearEmptyLayersPass : AnimatorPass<ClearEmptyLayersPass>
    {
        private const string ModularAvatarDummyLayer = "Modular Avatar: MMD Dummy";

        protected override bool IsEnabled(AnimatorConfig config) => config.ClearEmptyLayers;

        protected override void ProcessController(VirtualAnimatorController controller)
        {
            var syncedLayers = controller.Layers.Where(IsSynced);

            var sharedLayers = syncedLayers.Select(layer => layer.SyncedLayerIndex).ToHashSet();

            // A layer can be empty itself while a synced layer plays its own animations in its states
            controller.RemoveLayers(layer => IsEmptyLayer(layer) && !sharedLayers.Contains(layer.VirtualLayerIndex));
        }

        /// <summary>Whether it uses the states of another layer instead of its own.</summary>
        private static bool IsSynced(VirtualLayer layer) => layer.SyncedLayerIndex >= 0;

        private static bool IsEmptyLayer(VirtualLayer layer)
        {
            // VRChat uses the first layer's mask for the whole controller.
            // In FX, no mask there means that muscles are blocked.
            // Without this layer, the next one's mask would count instead,
            // and a hand mask lets FX override the hand poses
            if (layer.OriginalPhysicalLayerIndex == 0) return false;

            // I don't know how to handle this case better
            if (layer.Name == ModularAvatarDummyLayer) return false;

            if (layer.AvatarMask != null) return false;

            if (IsSynced(layer)) return false;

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
}
