using System.Collections.Generic;
using System.Linq;
using Inso.AvatarCommon;
using nadena.dev.modular_avatar.core;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Every animator on an avatar, each read only once.
    /// Make a new one after the avatar may have changed.
    /// </summary>
    internal sealed class AnimatorScan
    {
        private readonly Dictionary<Object, AnimatorProbe> Probes = new();

        public readonly List<AnimatorReference> References;

        /// <summary>
        /// Each controller once, with the first object that uses it.
        /// Objects that are left out of the build only count when there is no other.
        /// </summary>
        public readonly List<ConversionInput> Controllers = new();

        public AnimatorScan(VRCAvatarDescriptor avatar)
        {
            References = AnimatorReference.FindAll(avatar);

            var seen = new HashSet<Object>();

            foreach (var reference in References.OrderBy(reference => AvatarSearch.IsLeftOut(reference.Component)))
            {
                if (!seen.Add(reference.Asset)) continue;

                Controllers.Add(new ConversionInput
                {
                    Asset = reference.Asset,
                    Owner = reference.Component.transform,
                    PathRoot = PathRoot(reference.Component)
                });
            }
        }

        /// <summary>The controllers that stay in the build once these are converted.</summary>
        public IEnumerable<ConversionInput> Staying(ICollection<Object> converted)
        {
            return Controllers.Where(controller =>
                !converted.Contains(controller.Asset)
                && !AvatarSearch.IsLeftOut(controller.Owner));
        }

        public AnimatorProbe Probe(Object asset)
        {
            if (!Probes.TryGetValue(asset, out var probe))
            {
                probe = new AnimatorProbe(asset);
                Probes[asset] = probe;
            }

            return probe;
        }

        /// <summary>Where the animation paths of a component start.</summary>
        private static Transform PathRoot(MonoBehaviour component)
        {
            var target = RelativeRoot(component)?.Get(component);

            return target != null ? target.transform : component.transform;
        }

        private static AvatarObjectReference RelativeRoot(MonoBehaviour component)
        {
            return component switch
            {
                ModularAvatarMergeAnimator animator when animator.pathMode == MergeAnimatorPathMode.Relative => animator.relativePathRoot,
                ModularAvatarMergeBlendTree tree when tree.PathMode == MergeAnimatorPathMode.Relative => tree.RelativePathRoot,
                _ => null,
            };
        }
    }
}
