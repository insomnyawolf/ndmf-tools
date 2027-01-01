using Inso.Core;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf;

namespace Inso.BlendshapeSync
{
    /// <summary>
    /// Adds the sync components of Modular Avatar, which then syncs the values and the animations.
    /// </summary>
    internal sealed class AutomaticBlendshapeSyncPass : PassCore<AutomaticBlendshapeSyncPass>
    {
        protected override void Main(BuildContext context)
        {
            foreach (var automaticSync in GetComponentsInChildren<AutomaticBlendshapeSync>())
            {
                var sources = automaticSync.FindSourceMeshes();

                if (sources.Count == 0)
                {
                    NoSourceMeshWarning.Report(automaticSync);
                }
            }

            foreach (var match in BlendshapeMatcher.FindAll(context.AvatarRootObject))
            {
                AddSync(match);
            }
        }

        private static void AddSync(BlendshapeMatch match)
        {
            if (!match.Target.TryGetComponent<ModularAvatarBlendshapeSync>(out var sync))
            {
                sync = match.Target.gameObject.AddComponent<ModularAvatarBlendshapeSync>();
            }

            var binding = new BlendshapeBinding
            {
                ReferenceMesh = new AvatarObjectReference(match.Source.gameObject),
                Blendshape = match.ShapeName,
            };

            sync.Bindings.Add(binding);
        }
    }
}
