using System.Collections.Generic;
using Inso.AvatarCommon;
using nadena.dev.ndmf.animator;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    /// <summary>A place on the avatar that uses an animator controller or blend tree.</summary>
    internal sealed class AnimatorReference
    {
        public MonoBehaviour Component;

        /// <summary>Where on the component, as Unity's property path.</summary>
        public string Path;

        public Object Asset;

        public static List<AnimatorReference> FindAll(VRCAvatarDescriptor avatar)
        {
            var found = new List<AnimatorReference>();

            foreach (var component in avatar.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (component == null || !CanAddAnimators(component)) continue;

                using var data = new SerializedObject(component);

                foreach (var property in SerializedData.ObjectProperties(data))
                {
                    var asset = property.objectReferenceValue;

                    if (!(asset is RuntimeAnimatorController) && !(asset is BlendTree)) continue;

                    found.Add(new AnimatorReference { Component = component, Path = property.propertyPath, Asset = asset });
                }
            }

            return found;
        }

        /// <summary>
        /// Other components can hold a controller without adding it to the avatar,
        /// such as our own list of extra controllers.
        /// They must not count, because components that only hold old animators are removed.
        /// </summary>
        private static bool CanAddAnimators(MonoBehaviour component)
        {
            if (component is VRCAvatarDescriptor) return true;

            // Modular Avatar and other NDMF tools mark the components that add
            // animators with these
            if (component is IVirtualizeAnimatorController || component is IVirtualizeMotion) return true;

            return VrcFuryComponents.IsVrcFury(component);
        }
    }
}
