using System.Collections.Generic;
using System.Linq;
using Inso.AvatarCommon;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Finds layers of an old face tracking animator that native tracking does not replace,
    /// e.g. tracking-triggered effects.
    /// </summary>
    internal static class KeptLayers
    {
        private const string UnconvertedName = "FT Unconverted";

        /// <summary>
        /// A new controller with only the layers worth keeping, or null when there are none.
        /// The original is not changed.
        /// </summary>
        public static AnimatorController Extract(VRCAvatarDescriptor avatar, ConversionInput input, ICollection<AnimatorOutput> unconverted)
        {
            if (!(input.Asset is AnimatorController source)) return null;

            var usedParameters = new HashSet<string>();
            var layers = UntrackedLayers(avatar, input, source, usedParameters);

            if (unconverted != null)
            {
                layers.AddRange(UnconvertedLayers(source, unconverted, usedParameters));
            }

            if (layers.Count == 0) return null;

            return new AnimatorController
            {
                name = source.name + " (kept layers)",
                parameters = source.parameters.Where(parameter => usedParameters.Contains(parameter.name)).ToArray(),
                layers = layers.ToArray()
            };
        }

        /// <summary>
        /// Whole layers that do something on this avatar without following a tracking input.
        /// </summary>
        private static List<AnimatorControllerLayer> UntrackedLayers(VRCAvatarDescriptor avatar, ConversionInput input,
            AnimatorController source, HashSet<string> usedParameters)
        {
            var layers = new List<AnimatorControllerLayer>();

            foreach (var layer in source.layers)
            {
                if (layer.syncedLayerIndex >= 0 || layer.stateMachine == null) continue;

                var single = new AnimatorController { layers = new[] { layer } };
                var probe = new AnimatorProbe(single);

                // Blend trees that follow a tracking input are what native tracking takes over
                var followsTracking = probe.TrackedOutputs.Any();

                if (!followsTracking && single.animationClips.Any(clip => MovesSomething(avatar, input.PathRoot, clip)))
                {
                    layers.Add(layer);
                    usedParameters.UnionWith(probe.ReadParameters);
                }

                Object.DestroyImmediate(single);
            }

            return layers;
        }

        /// <summary>
        /// New layers with only the blend tree branches and tracking-timed clips that move
        /// the given outputs.
        /// </summary>
        private static List<AnimatorControllerLayer> UnconvertedLayers(AnimatorController source, ICollection<AnimatorOutput> unconverted,
            HashSet<string> usedParameters)
        {
            var layers = new List<AnimatorControllerLayer>();

            // The same branch is often there twice, for the wearer and for other
            // players. One is enough
            var remaining = new HashSet<AnimatorOutput>(unconverted);

            foreach (var state in source.layers.SelectMany(layer => StateMachines.States(layer.stateMachine)))
            {
                if (remaining.Count == 0) break;

                var isTimed = state.timeParameterActive && VrcftSources.Match(state.timeParameter) != null;

                if (!isTimed && !(state.motion is BlendTree)) continue;

                var tracked = TrackedOutputs(state.motion, isTimed).Where(remaining.Contains).ToList();

                if (tracked.Count == 0) continue;

                var found = new HashSet<AnimatorOutput>();
                var motion = MotionPruning.Prune(state.motion, tracked, found);

                if (motion == null) continue;

                remaining.ExceptWith(found);
                layers.Add(CreateLayer(state, motion, layers.Count + 1));

                usedParameters.UnionWith(new AnimatorProbe(motion).ReadParameters);

                if (state.timeParameterActive)
                {
                    usedParameters.Add(state.timeParameter);
                }
            }

            return layers;
        }

        /// <summary>
        /// What a motion moves because of tracking.
        /// Another branch, e.g. for gestures, may move the same thing without it.
        /// </summary>
        private static IEnumerable<AnimatorOutput> TrackedOutputs(Motion motion, bool isTimed)
        {
            var probe = new AnimatorProbe(motion);

            // Tracking sets the time of the whole motion, so everything in it follows
            return isTimed ? probe.Outputs : probe.TrackedOutputs;
        }

        private static AnimatorControllerLayer CreateLayer(AnimatorState original, Motion motion, int number)
        {
            var name = number == 1 ? UnconvertedName : $"{UnconvertedName} {number}";
            var layer = StateMachines.Layer(name, UnconvertedName, motion);
            var state = layer.stateMachine.defaultState;

            state.timeParameter = original.timeParameter;
            state.timeParameterActive = original.timeParameterActive;

            return layer;
        }

        /// <summary>Whether a clip changes something that this avatar has.</summary>
        private static bool MovesSomething(VRCAvatarDescriptor avatar, Transform owner, AnimationClip clip)
        {
            var bindings = AnimationUtility.GetCurveBindings(clip).Concat(AnimationUtility.GetObjectReferenceCurveBindings(clip));

            foreach (var binding in bindings)
            {
                if (binding.type == typeof(Animator)) continue;

                if (IsOnAvatar(avatar, owner, binding)) return true;
            }

            return false;
        }

        private static bool IsOnAvatar(VRCAvatarDescriptor avatar, Transform owner, EditorCurveBinding binding)
        {
            var output = new AnimatorOutput(binding);

            if (output.IsBlendshape)
            {
                var renderer = AvatarSearch.FindRenderer(avatar, owner, binding.path);
                var mesh = renderer != null ? renderer.sharedMesh : null;

                return mesh != null && mesh.GetBlendShapeIndex(output.ShapeName) >= 0;
            }

            if (binding.path == "") return false;

            return AvatarSearch.SearchRoots(avatar, owner).Any(root => AnimationUtility.GetAnimatedObject(root.gameObject, binding) != null);
        }
    }
}
