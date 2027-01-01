using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf.preview;
using UnityEngine;

namespace Inso.BlendshapeSync
{
    /// <summary>
    /// Shows the synced shapes in the scene.
    /// NDMF draws copies of the meshes and only those are changed.
    /// </summary>
    internal sealed class AutomaticSyncPreview : IRenderFilter
    {
        private static readonly TogglablePreviewNode Toggle = TogglablePreviewNode.Create(
            () => "Automatic Blendshape Sync",
            "org.duckdns.insomnyawolf.ndmf-tools/AutomaticBlendshapeSync");

        public IEnumerable<TogglablePreviewNode> GetPreviewControlNodes()
        {
            yield return Toggle;
        }

        public bool IsEnabled(ComputeContext context) => context.Observe(Toggle.IsEnabled);

        public ImmutableList<RenderGroup> GetTargetGroups(ComputeContext context)
        {
            var groups = ImmutableList.CreateBuilder<RenderGroup>();

            foreach (var avatar in context.GetAvatarRoots())
            {
                var automaticSyncs = context.GetComponentsInChildren<AutomaticBlendshapeSync>(avatar, true);

                if (automaticSyncs.Length == 0) continue;

                WatchForChanges(context, avatar, automaticSyncs);

                var matches = BlendshapeMatcher.FindAll(avatar);

                if (matches.Count == 0) continue;

                groups.Add(CreateGroup(matches));
            }

            return groups.ToImmutable();
        }

        public Task<IRenderFilterNode> Instantiate(
            RenderGroup group, IEnumerable<(Renderer, Renderer)> proxyPairs, ComputeContext context)
        {
            var matches = group.GetData<List<BlendshapeMatch>>();

            return Task.FromResult<IRenderFilterNode>(new AutomaticSyncNode(matches, proxyPairs));
        }

        /// <summary>
        /// The sources are in the group too, because other previews may have changed their shapes.
        /// </summary>
        private static RenderGroup CreateGroup(List<BlendshapeMatch> matches)
        {
            var renderers = matches
                .SelectMany(match => new Renderer[] { match.Source, match.Target })
                .Distinct();

            return RenderGroup.For(renderers).WithData(matches, (first, second) => first.SequenceEqual(second));
        }

        /// <summary>
        /// The matches are looked for again when anything that they depend on changes.
        /// </summary>
        private static void WatchForChanges(
            ComputeContext context, GameObject avatar, AutomaticBlendshapeSync[] automaticSyncs)
        {
            foreach (var automaticSync in automaticSyncs)
            {
                context.Observe(automaticSync);
                WatchEditorOnlyTags(context, automaticSync);
            }

            foreach (var renderer in context.GetComponentsInChildren<SkinnedMeshRenderer>(avatar, true))
            {
                // Watching the whole renderer would search again on every slider move
                context.Observe(renderer, watched => watched.sharedMesh);
                WatchEditorOnlyTags(context, renderer);
            }

            foreach (var sync in context.GetComponentsInChildren<ModularAvatarBlendshapeSync>(avatar, true))
            {
                context.Observe(sync);
            }
        }

        private static void WatchEditorOnlyTags(ComputeContext context, Component component)
        {
            foreach (var parent in context.ObservePath(component.transform))
            {
                context.Observe(parent.gameObject, watched => watched.tag);
            }
        }
    }
}
