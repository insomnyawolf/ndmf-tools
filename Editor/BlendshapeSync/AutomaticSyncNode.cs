using System.Collections.Generic;
using System.Linq;
using nadena.dev.ndmf.preview;
using UnityEngine;

namespace Inso.BlendshapeSync
{
    /// <summary>
    /// Copies the values from the sources to the drawn copies of their targets on every frame.
    /// </summary>
    internal sealed class AutomaticSyncNode : IRenderFilterNode
    {
        private readonly struct ShapeLink
        {
            public readonly BlendshapeMatch Match;
            public readonly int SourceIndex;
            public readonly int TargetIndex;

            public ShapeLink(BlendshapeMatch match, int sourceIndex, int targetIndex)
            {
                Match = match;
                SourceIndex = sourceIndex;
                TargetIndex = targetIndex;
            }
        }

        private readonly List<ShapeLink> Links = new();

        // NDMF prepares the preview with other copies than the ones it draws,
        // so these are replaced on every frame
        private readonly Dictionary<Renderer, SkinnedMeshRenderer> Copies = new();

        private readonly Renderer LastOriginal;

        public RenderAspects WhatChanged => RenderAspects.Shapes;

        public AutomaticSyncNode(List<BlendshapeMatch> matches, IEnumerable<(Renderer Original, Renderer Copy)> renderers)
        {
            foreach (var (original, copy) in renderers)
            {
                Copies[original] = (SkinnedMeshRenderer)copy;
                LastOriginal = original;
            }

            foreach (var match in matches)
            {
                AddLink(match);
            }
        }

        public void OnFrame(Renderer original, Renderer copy)
        {
            Copies[original] = (SkinnedMeshRenderer)copy;

            // NDMF gives them one by one and always in the same order.
            // Only after the last one all the copies are the ones of this frame
            if (original != LastOriginal) return;

            foreach (var link in Links)
            {
                CopyWeight(link);
            }
        }

        private void CopyWeight(ShapeLink link)
        {
            var source = FindShownSource(link.Match);
            var target = Copies[link.Match.Target];

            // They can be deleted before NDMF prepares the next preview
            if (source == null || target == null) return;

            var weight = source.GetBlendShapeWeight(link.SourceIndex);

            target.SetBlendShapeWeight(link.TargetIndex, weight);
        }

        private void AddLink(BlendshapeMatch match)
        {
            // Hidden meshes have no copy, so there is nothing to show on them
            if (!Copies.TryGetValue(match.Target, out var target)) return;

            // Other previews can remove shapes from the copies
            var sourceIndex = FindShape(FindShownSource(match), match.ShapeName);
            var targetIndex = FindShape(target, match.ShapeName);

            if (sourceIndex < 0 || targetIndex < 0) return;

            Links.Add(new ShapeLink(match, sourceIndex, targetIndex));
        }

        /// <summary>
        /// A hidden source has no copy, but its own values can still be followed.
        /// </summary>
        private SkinnedMeshRenderer FindShownSource(BlendshapeMatch match)
        {
            return Copies.TryGetValue(match.Source, out var copy) ? copy : match.Source;
        }

        private static int FindShape(SkinnedMeshRenderer renderer, string shapeName)
        {
            return renderer.sharedMesh == null ? -1 : renderer.sharedMesh.GetBlendShapeIndex(shapeName);
        }
    }
}
