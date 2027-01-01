using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Inso.AvatarCommon
{
    internal static class AvatarSearch
    {
        private const string EditorOnlyTag = "EditorOnly";

        /// <summary>
        /// The object that makes this one be left out of builds, or null when it is built normally.
        /// </summary>
        public static Transform EditorOnlyParent(Transform transform)
        {
            for (var current = transform; current != null; current = current.parent)
            {
                if (current.CompareTag(EditorOnlyTag)) return current;
            }

            return null;
        }

        public static bool IsLeftOut(Component component) => EditorOnlyParent(component.transform) != null;

        /// <summary>
        /// Every component of a type, without the ones that the build leaves out.
        /// </summary>
        public static IEnumerable<T> ComponentsInBuild<T>(GameObject avatar) where T : Component
        {
            // Components of a script that is not installed are null
            return avatar.GetComponentsInChildren<T>(true).Where(component => component != null && !IsLeftOut(component));
        }

        /// <summary>
        /// Where an animation path can start: the owner, its parents, then the avatar.
        /// </summary>
        public static IEnumerable<Transform> SearchRoots(VRCAvatarDescriptor avatar, Transform owner)
        {
            for (var current = owner; current != null && current != avatar.transform; current = current.parent)
            {
                yield return current;
            }

            yield return avatar.transform;
        }

        public static SkinnedMeshRenderer FindRenderer(VRCAvatarDescriptor avatar, Transform owner, string path)
        {
            foreach (var root in SearchRoots(avatar, owner))
            {
                var found = root.Find(path);

                if (found != null && found.TryGetComponent<SkinnedMeshRenderer>(out var renderer)) return renderer;
            }

            return null;
        }
    }
}
