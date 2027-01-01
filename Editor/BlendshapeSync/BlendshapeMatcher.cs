using System.Collections.Generic;
using System.Linq;
using Inso.AvatarCommon;
using nadena.dev.modular_avatar.core;
using UnityEngine;

namespace Inso.BlendshapeSync
{
    /// <summary>
    /// Decides which blendshapes are synced. It changes nothing, so the build, the scene preview
    /// and the inspector can all use it and always agree.
    /// </summary>
    internal static class BlendshapeMatcher
    {
        public static List<BlendshapeMatch> FindAll(GameObject avatar)
        {
            var matches = new List<BlendshapeMatch>();
            var automaticSyncs = AvatarSearch.ComponentsInBuild<AutomaticBlendshapeSync>(avatar).ToList();

            if (automaticSyncs.Count == 0) return matches;

            var renderers = AvatarSearch.ComponentsInBuild<SkinnedMeshRenderer>(avatar)
                .Where(renderer => renderer.sharedMesh != null)
                .ToList();

            // Modular Avatar doesn't pass animations through a chain of synced meshes,
            // so a source never follows another one
            var allSources = automaticSyncs.SelectMany(automaticSync => automaticSync.FindSourceMeshes()).ToHashSet();
            var possibleTargets = renderers.Where(renderer => !allSources.Contains(renderer)).ToList();
            var takenShapes = FindShapesSyncedByHand(possibleTargets);

            foreach (var automaticSync in automaticSyncs)
            {
                var sources = automaticSync.FindSourceMeshes().Where(renderers.Contains);
                var sourceByShape = FindSourceShapes(sources, automaticSync.IgnoredBlendshapes);

                foreach (var target in possibleTargets.Except(automaticSync.FindIgnoredMeshes()))
                {
                    AddMatches(target, sourceByShape, takenShapes, matches);
                }
            }

            return matches;
        }

        public static IEnumerable<string> ShapeNames(Mesh mesh)
        {
            for (var index = 0; index < mesh.blendShapeCount; index++)
            {
                yield return mesh.GetBlendShapeName(index);
            }
        }

        private static Dictionary<string, SkinnedMeshRenderer> FindSourceShapes(
            IEnumerable<SkinnedMeshRenderer> sources, List<string> ignoredShapes)
        {
            var sourceByShape = new Dictionary<string, SkinnedMeshRenderer>();

            foreach (var source in sources)
            {
                foreach (var shapeName in ShapeNames(source.sharedMesh))
                {
                    // The first source that has the shape wins
                    sourceByShape.TryAdd(shapeName, source);
                }
            }

            foreach (var ignoredShape in ignoredShapes)
            {
                sourceByShape.Remove(ignoredShape);
            }

            return sourceByShape;
        }

        private static void AddMatches(
            SkinnedMeshRenderer target,
            Dictionary<string, SkinnedMeshRenderer> sourceByShape,
            HashSet<(SkinnedMeshRenderer, string)> takenShapes,
            List<BlendshapeMatch> matches)
        {
            foreach (var shapeName in ShapeNames(target.sharedMesh))
            {
                if (!sourceByShape.TryGetValue(shapeName, out var source)) continue;

                // Two syncs on the same shape would overwrite each other
                var isFree = takenShapes.Add((target, shapeName));

                if (!isFree) continue;

                matches.Add(new BlendshapeMatch(source, target, shapeName));
            }
        }

        private static HashSet<(SkinnedMeshRenderer, string)> FindShapesSyncedByHand(List<SkinnedMeshRenderer> renderers)
        {
            var syncedShapes = new HashSet<(SkinnedMeshRenderer, string)>();

            foreach (var renderer in renderers)
            {
                if (!renderer.TryGetComponent<ModularAvatarBlendshapeSync>(out var sync)) continue;

                foreach (var binding in sync.Bindings.Where(binding => IsWorking(binding, sync)))
                {
                    var hasOwnName = !string.IsNullOrWhiteSpace(binding.LocalBlendshape);

                    syncedShapes.Add((renderer, hasOwnName ? binding.LocalBlendshape : binding.Blendshape));
                }
            }

            return syncedShapes;
        }

        /// <summary>
        /// Clothes made for another avatar can have syncs that lead to nothing.
        /// Modular Avatar ignores those, so the shape is still free.
        /// </summary>
        private static bool IsWorking(BlendshapeBinding binding, ModularAvatarBlendshapeSync sync)
        {
            var source = binding.ReferenceMesh?.Get(sync);

            if (source == null) return false;
            if (!source.TryGetComponent<SkinnedMeshRenderer>(out var renderer)) return false;
            if (renderer.sharedMesh == null) return false;

            return renderer.sharedMesh.GetBlendShapeIndex(binding.Blendshape) >= 0;
        }
    }
}
