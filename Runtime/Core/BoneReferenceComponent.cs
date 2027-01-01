using System;
using System.Collections.Generic;
using nadena.dev.ndmf.runtime;
using UnityEngine;
using UnnamedUiToolkit;

namespace Inso.Core
{
    public abstract class BoneReferenceComponent : InsoComponentBase
    {
        public const string RootAvatarSubPath = "$$AVATAR";

        // It is kept as written even if it doesn't exist, the object may be created later
        public string SubPath;

        public HumanBodyBones BoneReference = HumanBodyBones.LastBone;

        public bool HasBone => BoneReference != HumanBodyBones.LastBone;
        public bool HasPath => !string.IsNullOrWhiteSpace(SubPath);

        /// <summary>
        /// Only the bone and the path are saved, so it also works on other avatars.
        /// Null when they lead to nothing.
        /// </summary>
        [Show]
        public Transform Target
        {
            get => FindTarget();
            set => SaveTarget(value);
        }

        private Transform FindTarget()
        {
            if (!HasBone && !HasPath) return null;

            var avatar = RuntimeUtil.FindAvatarInParents(transform);

            if (avatar == null) return null;
            if (SubPath == RootAvatarSubPath) return avatar;

            var pathStart = HasBone ? FindBone(avatar) : avatar;

            if (pathStart == null) return null;
            if (!HasPath) return pathStart;

            // Null when it doesn't exist. Using the bone instead would build the avatar wrong
            // without telling the user
            return pathStart.Find(SubPath);
        }

        private Transform FindBone(Transform avatar)
        {
            var animator = avatar.GetComponent<Animator>();

            if (animator == null || !animator.isHuman) return null;

            return animator.GetBoneTransform(BoneReference);
        }

        private void SaveTarget(Transform target)
        {
            if (target == null)
            {
                SaveReference(HumanBodyBones.LastBone, null);
                return;
            }

            var avatar = RuntimeUtil.FindAvatarInParents(transform);

            // The inspector shows these messages next to the field
            if (avatar == null) throw new InvalidOperationException($"'{name}' has to be inside an avatar to choose a target.");
            if (!target.IsChildOf(avatar)) throw new InvalidOperationException($"'{target.name}' isn't part of the avatar '{avatar.name}'.");

            if (target == avatar)
            {
                SaveReference(HumanBodyBones.LastBone, RootAvatarSubPath);
                return;
            }

            var humanBones = GetHumanBones(avatar);
            var pathStart = target;

            while (pathStart != avatar && !humanBones.ContainsKey(pathStart))
            {
                pathStart = pathStart.parent;
            }

            var bone = pathStart == avatar ? HumanBodyBones.LastBone : humanBones[pathStart];
            var path = RuntimeUtil.RelativePath(pathStart.gameObject, target.gameObject);

            SaveReference(bone, path);
        }

        private void SaveReference(HumanBodyBones bone, string path)
        {
            BoneReference = bone;
            SubPath = path;
        }

        private static Dictionary<Transform, HumanBodyBones> GetHumanBones(Transform avatar)
        {
            var humanBones = new Dictionary<Transform, HumanBodyBones>();
            var animator = avatar.GetComponent<Animator>();

            if (animator == null || !animator.isHuman) return humanBones;

            // LastBone only marks the end of the enum
            for (var boneType = HumanBodyBones.Hips; boneType < HumanBodyBones.LastBone; boneType++)
            {
                var bone = animator.GetBoneTransform(boneType);

                if (bone != null)
                {
                    humanBones[bone] = boneType;
                }
            }

            return humanBones;
        }
    }
}
