using System;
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
    // Workaround for a VRChat bug: with native tracking the eye bones turn far less than the
    // avatar allows.
    // https://feedback.vrchat.com/bug-reports/p/eye-gaze-range-is-severely-reduced-when-using-native-face-tracking-eye-gaze-mode
    //
    // To remove it once VRChat fixes that:
    // 1. Delete this folder and EyeTurningTests.cs
    // 2. Delete the lines that no longer compile, in NativeFaceTracking.cs and MappingPreview.cs
    // 3. Delete the sentence about it in the tooltip of Eye Movement Range

    /// <summary>
    /// Turns the eyeballs with extra bones inside the eye bones, for eyes that no look shape
    /// moves. VRChat doesn't know about these bones, so it can't hold them back.
    /// </summary>
    internal static class EyeTurning
    {
        public const string Note = "The look shapes don't move the eyeballs, so the build turns the eyeballs with bones of its own.";

        private const string Name = "Eye turning";

        // Not named like VRCFT parameters, those can switch native eye tracking off
        private const string SidewaysLeft = "Inso/EyeTurning/LeftX";
        private const string SidewaysRight = "Inso/EyeTurning/RightX";
        private const string UpDown = "Inso/EyeTurning/Y";
        private const string AlwaysOne = "Inso/EyeTurning/One";

        // Shapes that only move the lids stay far below this
        private const float SmallestMovement = 0.02f;

        // Trackers hardly report more than this, even for the furthest look.
        // The old VRCFT templates use the same value
        private const float FullInput = 0.7f;

        // How far the iris moves at the furthest look, compared to the distance between the eyes.
        // Further than this it disappears behind the lids, tried on several avatars
        private const float SidewaysMovement = 0.17f;
        private const float UpDownMovement = 0.115f;

        // Eyes reach less far diagonally. At the full range in both directions,
        // the back of big eyeballs sticks out of the head
        private const float CornerReach = 0.75f;

        // The value never changes, so the shortest clip is enough
        private const float ClipSeconds = 1 / 60f;

        private static readonly string[] RotationProperties =
        {
            "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w"
        };

        /// <summary>Whether native tracking alone would barely move the eyes.</summary>
        public static bool IsNeeded(VRCAvatarDescriptor avatar, FaceTrackingToVRChatNative settings, ConversionResult result)
        {
            if (settings.eyeTurnRange <= 0) return false;

            var lookShapes = result.Mappings
                .Where(mapping => mapping.IsEnabled && mapping.Key.StartsWith(VrcftSources.EyeLookKeys, StringComparison.Ordinal))
                .Select(mapping => mapping.Shape)
                .Distinct()
                .ToList();

            var didEyesMove = avatar.enableEyeLook || result.HasEyeRotation || lookShapes.Count > 0;

            if (!didEyesMove) return false;

            var (leftEye, rightEye) = FindEyes(avatar);

            if (leftEye == null || rightEye == null) return false;

            var meshes = new[] { new EyeMesh(avatar, leftEye), new EyeMesh(avatar, rightEye) };

            if (meshes.Any(mesh => mesh.Weight < EyeMovement.SmallestWeight)) return false;

            return !lookShapes.Any(shape => meshes.Any(mesh => mesh.Movement(shape) >= SmallestMovement));
        }

        /// <summary>Only call this on the build copy.</summary>
        /// <param name="mostDegrees">the eyeballs never turn further than this.</param>
        public static void Add(VRCAvatarDescriptor avatar, ModularAvatarNativeFT nativeTracking, float mostDegrees)
        {
            var (leftEye, rightEye) = FindEyes(avatar);
            var range = FindRange(avatar, leftEye, rightEye, mostDegrees);

            EyeAttachment.Attach(avatar, leftEye);
            EyeAttachment.Attach(avatar, rightEye);

            var leftBone = AddBone(avatar, leftEye);
            var rightBone = AddBone(avatar, rightEye);

            AddInput(nativeTracking, SidewaysLeft, "EyeLeftX");
            AddInput(nativeTracking, SidewaysRight, "EyeRightX");

            // Both eyes together, so they always look equally high
            AddInput(nativeTracking, UpDown, "EyeY");

            var motion = new BlendTree
            {
                name = Name,
                blendType = BlendTreeType.Direct,
                children = new[]
                {
                    AlwaysOn(CreateLook(avatar, leftBone, SidewaysLeft, range)),
                    AlwaysOn(CreateLook(avatar, rightBone, SidewaysRight, range))
                }
            };

            AddAnimator(avatar, motion);

            // VRChat must only move the shapes, or the eyes would turn twice
            nativeTracking.EyeGaze = ModularAvatarNativeFT.EyeGazeOverride.FaceTracking;

            Debug.Log(FaceTrackingConversion.LogPrefix + Note);
        }

        /// <summary>
        /// How many degrees the eyeballs turn at the furthest look, sideways (x) and up or down (y).
        /// The deeper the bone sits in the head, the further the iris moves with every degree.
        /// </summary>
        public static Vector2 FindRange(VRCAvatarDescriptor avatar, Transform leftEye, Transform rightEye, float mostDegrees)
        {
            var forward = avatar.transform.forward;
            var leftDepth = new EyeMesh(avatar, leftEye).Depth(leftEye.position, forward);
            var rightDepth = new EyeMesh(avatar, rightEye).Depth(rightEye.position, forward);

            // The same for both eyes, or they would look in different directions
            var depth = Mathf.Max(leftDepth, rightDepth);
            var eyeDistance = Vector3.Distance(leftEye.position, rightEye.position);

            float Degrees(float movement)
            {
                var wanted = movement * eyeDistance;

                // Even a quarter turn doesn't move the iris too far
                if (depth <= wanted) return mostDegrees;

                return Mathf.Min(mostDegrees, Mathf.Asin(wanted / depth) * Mathf.Rad2Deg);
            }

            return new Vector2(Degrees(SidewaysMovement), Degrees(UpDownMovement));
        }

        /// <summary>
        /// The eye bones, or null for the ones that don't exist. The old VRCFT templates worked
        /// without Eye Look in the descriptor, so the bones can be missing there.
        /// </summary>
        private static (Transform Left, Transform Right) FindEyes(VRCAvatarDescriptor avatar)
        {
            var eyes = avatar.customEyeLookSettings;

            if (eyes.leftEye != null && eyes.rightEye != null) return (eyes.leftEye, eyes.rightEye);

            var isHuman = avatar.TryGetComponent<Animator>(out var animator) && animator.isHuman;

            if (!isHuman) return (null, null);

            return (animator.GetBoneTransform(HumanBodyBones.LeftEye), animator.GetBoneTransform(HumanBodyBones.RightEye));
        }

        private static Transform AddBone(VRCAvatarDescriptor avatar, Transform eye)
        {
            var bone = new GameObject($"{eye.name} ({Name})").transform;
            var children = eye.Cast<Transform>().ToList();

            bone.SetParent(eye, worldPositionStays: false);

            // Irises and highlights can have their own bones
            foreach (var child in children)
            {
                child.SetParent(bone, worldPositionStays: false);
            }

            foreach (var renderer in avatar.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!renderer.bones.Contains(eye)) continue;

                renderer.bones = renderer.bones.Select(current => current == eye ? bone : current).ToArray();
            }

            return bone;
        }

        private static void AddInput(ModularAvatarNativeFT nativeTracking, string parameter, string source)
        {
            nativeTracking.ParameterBehaviors.Add(new ModularAvatarNativeFT.ParameterBehavior
            {
                Target = ModularAvatarNativeFT.BehaviorTarget.ForwardToAnimator,
                AnimatorParameter = parameter,
                Combine = ModularAvatarNativeFT.BehaviorCombine.Custom,
                Expression = VrcftSources.All[source].Expression
            });
        }

        private static ChildMotion AlwaysOn(Motion motion)
        {
            return new ChildMotion { motion = motion, directBlendParameter = AlwaysOne, timeScale = 1 };
        }

        /// <summary>
        /// Also has the corners, so looking down a bit takes little away from looking sideways.
        /// </summary>
        private static BlendTree CreateLook(VRCAvatarDescriptor avatar, Transform bone, string sideways, Vector2 range)
        {
            var steps = new[] { -1, 0, 1 };
            var children = new List<ChildMotion>();

            foreach (var x in steps)
            {
                foreach (var y in steps)
                {
                    var isCorner = x != 0 && y != 0;
                    var turn = new Vector2(x, y) * range * (isCorner ? CornerReach : 1);

                    children.Add(new ChildMotion
                    {
                        motion = CreateClip(avatar, bone, turn.x, turn.y),
                        position = new Vector2(x, y) * FullInput,
                        timeScale = 1
                    });
                }
            }

            return new BlendTree
            {
                name = bone.name,
                blendType = BlendTreeType.FreeformCartesian2D,
                blendParameter = sideways,
                blendParameterY = UpDown,
                children = children.ToArray()
            };
        }

        private static AnimationClip CreateClip(VRCAvatarDescriptor avatar, Transform bone, float right, float up)
        {
            var clip = new AnimationClip { name = $"{bone.name} right {right} up {up}" };
            var path = AnimationUtility.CalculateTransformPath(bone, avatar.transform);
            var rotation = Turn(avatar, bone, right, up);

            for (var i = 0; i < RotationProperties.Length; i++)
            {
                var binding = EditorCurveBinding.FloatCurve(path, typeof(Transform), RotationProperties[i]);

                AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0, ClipSeconds, rotation[i]));
            }

            return clip;
        }

        /// <summary>
        /// Seen from the avatar, because every rig points its eye bones in another direction.
        /// </summary>
        private static Quaternion Turn(VRCAvatarDescriptor avatar, Transform bone, float right, float up)
        {
            var fromAvatar = Quaternion.Inverse(avatar.transform.rotation) * bone.rotation;
            var turn = Quaternion.Inverse(fromAvatar) * Quaternion.Euler(-up, right, 0) * fromAvatar;

            // The same rotation can also be written as the long way around, which would blend wrong
            return turn.w < 0 ? new Quaternion(-turn.x, -turn.y, -turn.z, -turn.w) : turn;
        }

        private static void AddAnimator(VRCAvatarDescriptor avatar, Motion motion)
        {
            var controller = new AnimatorController { name = Name };

            controller.AddParameter(SidewaysLeft, AnimatorControllerParameterType.Float);
            controller.AddParameter(SidewaysRight, AnimatorControllerParameterType.Float);
            controller.AddParameter(UpDown, AnimatorControllerParameterType.Float);

            controller.AddParameter(new AnimatorControllerParameter
            {
                name = AlwaysOne,
                type = AnimatorControllerParameterType.Float,
                defaultFloat = 1
            });

            controller.AddLayer(StateMachines.Layer(Name, Name, motion));

            var holder = new GameObject(Name);

            holder.transform.SetParent(avatar.transform, worldPositionStays: false);

            var merge = holder.AddComponent<ModularAvatarMergeAnimator>();

            merge.animator = controller;
            merge.layerType = VRCAvatarDescriptor.AnimLayerType.FX;
            merge.pathMode = MergeAnimatorPathMode.Absolute;
            merge.matchAvatarWriteDefaults = false;
        }
    }
}
