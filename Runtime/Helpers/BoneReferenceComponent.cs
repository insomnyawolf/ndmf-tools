using nadena.dev.ndmf.runtime;
using System.Collections.Generic;
using UnityEngine;
using UnnamedUiToolkit;

public abstract class BoneReferenceComponent : InsoComponentBase
{
    public const string RootAvatarSubPath = "$$AVATAR";

    // Delayed because a half written path points to nothing.
    // It is kept as written even if it doesn't exist, the object may be created later
    [OnChangeDelayed(nameof(UpdateDynamicMapping))]
    [OnExternalChange(nameof(UpdateDynamicMapping))]
    public string SubPath;

    [OnChange(nameof(UpdateDynamicMapping))]
    [OnExternalChange(nameof(UpdateDynamicMapping))]
    public HumanBodyBones BoneReference = HumanBodyBones.LastBone;

    private Transform TargetInternal;

    [OnChange(nameof(UpdateStaticMapping))]
    public Transform Target
    {
        get
        {
            if (TargetInternal == null)
            {
                TargetInternal = GetDynamicMapping();
            }

            return TargetInternal;
        }
        set
        {
            TargetInternal = value;

            // The getter would find the old target again if the path was still there
            if (value == null) ClearMapping();
        }
    }

    private void OnTransformParentChanged() => UpdateDynamicMapping();

    private void UpdateDynamicMapping()
    {
        TargetInternal = GetDynamicMapping();
    }

    private Transform GetDynamicMapping()
    {
        var hasBone = BoneReference != HumanBodyBones.LastBone;
        var hasPath = !string.IsNullOrWhiteSpace(SubPath);

        if (!hasBone && !hasPath) return null;

        var avatar = RuntimeUtil.FindAvatarInParents(transform);

        if (avatar == null) return null;

        if (SubPath == RootAvatarSubPath) return avatar;

        var pathStart = hasBone ? FindBone(avatar) : avatar;

        if (pathStart == null) return null;

        if (!hasPath) return pathStart;

        // Null when it doesn't exist. Using the bone instead would build the avatar wrong without telling the user
        return pathStart.Find(SubPath);
    }

    private Transform FindBone(Transform avatar)
    {
        var animator = avatar.GetComponent<Animator>();

        if (animator == null || !animator.isHuman) return null;

        return animator.GetBoneTransform(BoneReference);
    }

    private void ClearMapping()
    {
        SubPath = null;
        BoneReference = HumanBodyBones.LastBone;
    }

    private void UpdateStaticMapping()
    {
        var avatar = RuntimeUtil.FindAvatarInParents(transform);

        // Prevents issues when saving to prefabs that are not complete avatars
        if (avatar == null) return;

        if (TargetInternal == null) return;

        // The path or the bone was edited and led here, so they are already right
        if (TargetInternal == GetDynamicMapping()) return;

        if (TargetInternal == avatar)
        {
            SubPath = RootAvatarSubPath;
            BoneReference = HumanBodyBones.LastBone;
            return;
        }

        if (!avatar.TryGetComponent<Animator>(out var animator)) return;

        var humanBones = GetHumanBones(animator);
        var pathStart = TargetInternal;

        while (pathStart != avatar && !humanBones.ContainsKey(pathStart))
        {
            pathStart = pathStart.parent;
        }

        BoneReference = pathStart == avatar ? HumanBodyBones.LastBone : humanBones[pathStart];
        SubPath = RuntimeUtil.RelativePath(pathStart.gameObject, TargetInternal.gameObject);
    }

    private static Dictionary<Transform, HumanBodyBones> GetHumanBones(Animator animator)
    {
        var humanBones = new Dictionary<Transform, HumanBodyBones>();

        if (!animator.isHuman) return humanBones;

        // LastBone only marks the end of the enum
        for (var boneType = HumanBodyBones.Hips; boneType < HumanBodyBones.LastBone; boneType++)
        {
            var bone = animator.GetBoneTransform(boneType);

            if (bone != null) humanBones[bone] = boneType;
        }

        return humanBones;
    }
}
