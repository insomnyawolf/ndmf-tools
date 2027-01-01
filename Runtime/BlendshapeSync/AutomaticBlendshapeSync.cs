using System;
using System.Collections.Generic;
using System.Linq;
using Inso.Core;
using nadena.dev.modular_avatar.core;
using UnityEngine;
using UnnamedUiToolkit;

namespace Inso.BlendshapeSync
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Inso Tools/Automatic Blendshape Sync")]
    [InsoHeader("Automatic Blendshape Sync", Description = "Makes the clothes follow the blendshapes of the body that have the same name")]
    [InsoExperimental]
    [SyncMatches]
    [HelpURL("")]
    public class AutomaticBlendshapeSync : InsoComponentBase
    {
        // The references also save the path, so this works on other avatars when it is in a prefab

        [OnChange(nameof(RefuseWithoutMesh))]
        [field: Tooltip("The meshes to copy from, usually the body. If several have the same blendshape, the first one is used.")]
        [field: SerializeField]
        public List<AvatarObjectReference> SourceMeshes { get; set; } = new();

        [OnChange(nameof(RefuseWithoutMesh))]
        [field: Tooltip("These meshes won't follow the sources.")]
        [field: SerializeField]
        public List<AvatarObjectReference> IgnoredMeshes { get; set; } = new();

        [field: Tooltip("Names of the blendshapes that nothing should follow.")]
        [field: SerializeField]
        public List<string> IgnoredBlendshapes { get; set; } = new();

        /// <summary>The ones that exist on this avatar, without repeating any.</summary>
        public List<SkinnedMeshRenderer> FindSourceMeshes() => FindMeshes(SourceMeshes);

        /// <summary>The ones that exist on this avatar, without repeating any.</summary>
        public List<SkinnedMeshRenderer> FindIgnoredMeshes() => FindMeshes(IgnoredMeshes);

        /// <summary>The saved paths that lead to no mesh on this avatar.</summary>
        public List<string> FindMissingPaths()
        {
            return SourceMeshes.Concat(IgnoredMeshes)
                .Where(reference => !string.IsNullOrEmpty(reference.referencePath))
                .Where(reference => FindMesh(reference) == null)
                .Select(reference => reference.referencePath)
                .Distinct()
                .ToList();
        }

        private List<SkinnedMeshRenderer> FindMeshes(List<AvatarObjectReference> references)
        {
            return references.Select(FindMesh).Where(mesh => mesh != null).Distinct().ToList();
        }

        private SkinnedMeshRenderer FindMesh(AvatarObjectReference reference)
        {
            var target = reference.Get(this);

            return target == null ? null : target.GetComponent<SkinnedMeshRenderer>();
        }

        private void RefuseWithoutMesh(List<AvatarObjectReference> references)
        {
            var refusedNames = new List<string>();

            foreach (var reference in references)
            {
                var target = reference.Get(this);

                // A path that isn't found is kept, it can exist on another avatar
                if (target == null) continue;
                if (target.TryGetComponent<SkinnedMeshRenderer>(out _)) continue;

                refusedNames.Add($"'{target.name}'");
                reference.Set(null);
            }

            if (refusedNames.Count == 0) return;

            var message = $"{string.Join(", ", refusedNames)} was removed because it has no Skinned Mesh Renderer.";

            // The inspector shows it next to the list
            throw new CallbackException(message, MessageLevel.Warning);
        }
    }

    /// <summary>Shows what will be synced below the settings.</summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class SyncMatchesAttribute : Attribute { }
}
