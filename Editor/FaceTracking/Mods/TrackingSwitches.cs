using System.Collections.Generic;
using System.Linq;
using Inso.AvatarCommon;
using nadena.dev.modular_avatar.core;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    /// <summary>
    /// An always-on layer that copies VRChat's built-in tracking state into the old "tracking
    /// active" parameters.
    /// </summary>
    internal static class TrackingSwitches
    {
        private const string Name = "VRCFT tracking switches";

        // It has to run before the mods that read the parameters
        private const int LayerPriority = -1000;

        // The value never changes, so the shortest clip is enough
        private const float ClipSeconds = 1 / 60f;

        /// <param name="switches">old parameter to the built-in one it copies.</param>
        public static void Add(VRCAvatarDescriptor avatar, IEnumerable<KeyValuePair<string, string>> switches)
        {
            var holder = new GameObject(Name);

            holder.transform.SetParent(avatar.transform, worldPositionStays: false);

            var merge = holder.AddComponent<ModularAvatarMergeAnimator>();

            merge.animator = CreateController(switches);
            merge.layerType = VRCAvatarDescriptor.AnimLayerType.FX;
            merge.pathMode = MergeAnimatorPathMode.Absolute;
            merge.matchAvatarWriteDefaults = false;
            merge.layerPriority = LayerPriority;
        }

        private static AnimatorController CreateController(IEnumerable<KeyValuePair<string, string>> switches)
        {
            var controller = new AnimatorController { name = Name };
            var tree = new BlendTree { name = "Tracking switches", blendType = BlendTreeType.Direct };
            var children = new List<ChildMotion>();

            foreach (var group in switches.GroupBy(pair => pair.Value, pair => pair.Key))
            {
                var builtIn = group.Key;

                controller.AddParameter(builtIn, AnimatorControllerParameterType.Float);

                foreach (var oldParameter in group)
                {
                    controller.AddParameter(oldParameter, AnimatorControllerParameterType.Float);
                }

                children.Add(new ChildMotion
                {
                    motion = CreateClip(builtIn, group),
                    directBlendParameter = builtIn,
                    timeScale = 1
                });
            }

            tree.children = children.ToArray();
            controller.AddLayer(StateMachines.Layer(Name, "Switches", tree));

            return controller;
        }

        /// <summary>A clip that sets all of these parameters to 1.</summary>
        private static AnimationClip CreateClip(string name, IEnumerable<string> parameters)
        {
            var clip = new AnimationClip { name = name };

            foreach (var parameter in parameters)
            {
                var binding = EditorCurveBinding.FloatCurve("", typeof(Animator), parameter);
                var alwaysOn = AnimationCurve.Constant(0, ClipSeconds, 1);

                AnimationUtility.SetEditorCurve(clip, binding, alwaysOn);
            }

            return clip;
        }
    }
}
