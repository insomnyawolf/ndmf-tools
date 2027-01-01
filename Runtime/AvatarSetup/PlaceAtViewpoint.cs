using Inso.Core;
using UnityEngine;

//#undef VRC_SDK_VRCSDK3
//#define CVR_CCK_EXISTS

#if VRC_SDK_VRCSDK3
using VRC.SDK3.Avatars.Components;
#endif

#if CVR_CCK_EXISTS
using ABI.CCK.Components;
using UnityEngine.Animations;
#endif

namespace Inso.AvatarSetup
{
    [ExecuteInEditMode]
    [DisallowMultipleComponent]
    [AddComponentMenu("Inso Tools/Place At Viewpoint")]
    [InsoHeader("Place At Viewpoint", Description = "Puts this object at the avatar's viewpoint")]
    [InsoExperimental]
    [HelpURL("")]
    public class PlaceAtViewpoint : InsoComponentBase
    {
        // Unity only shows the enabled checkbox when a method like this one exists
        private void Start() { }

        private void OnValidate()
        {
            if (!isActiveAndEnabled) return;

            if (Application.isPlaying) return;

            SetPosition(GetViewPosition());
        }

        public Vector3 GetViewPosition()
        {
    #if VRC_SDK_VRCSDK3

            var avatar = GetComponentInParent<VRCAvatarDescriptor>();

            if (avatar == null) return Vector3.zero;

            return ToWorld(avatar.ViewPosition, avatar.transform);

    #elif CVR_CCK_EXISTS

            var avatar = GetComponentInParent<CVRAvatar>();

            if (avatar == null) return;

            Vector3 viewPosition = ToWorld(avatar.viewPosition, avatar.transform);

            viewPosition = avatar.transform.InverseTransformPoint(viewPosition);

            var root = avatar.gameObject;

            var cvrParamStream = root.GetComponent<CVRParameterStream>();

            if (cvrParamStream)
            {
                foreach (var entry in cvrParamStream.entries)
                {
                    entry.target = root.gameObject;
                    entry.targetType = CVRParameterStreamEntry.TargetType.AvatarAnimator;
                }
            }

            return viewPosition;

    #else
            throw new System.NotImplementedException("This script requires either VRCSDK3 or CVR CCK to function properly.");
    #endif
        }

        /// <summary>The view position ignores the avatar's scale.</summary>
        private static Vector3 ToWorld(Vector3 viewPosition, Transform avatar)
        {
            return avatar.position + avatar.rotation * viewPosition;
        }

        public void SetPosition(Vector3 position)
        {
            transform.SetPositionAndRotation(position, Quaternion.identity);
        }
    }
}
