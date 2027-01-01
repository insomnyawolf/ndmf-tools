using System.Linq;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    /// <summary>Lets the eye bones turn further than the avatar's own settings allow.</summary>
    internal static class EyeMovement
    {
        /// <summary>How far eyes turn at the furthest look, unless the user changes it.</summary>
        public const float NormalDegrees = 30;

        // Eyes that follow their bone less than this are not really attached to it
        public const float SmallestWeight = 0.05f;
        private const float MostDegrees = 90;

        // Turns smaller than this have no clear direction
        private const float SmallestTurn = 0.5f;

        public static bool CanTurn(VRCAvatarDescriptor avatar)
        {
            var eyes = avatar.customEyeLookSettings;

            return avatar.enableEyeLook && eyes.leftEye != null && eyes.rightEye != null;
        }

        public static void Widen(VRCAvatarDescriptor avatar, float degrees)
        {
            var eyes = avatar.customEyeLookSettings;
            var straight = eyes.eyesLookingStraight;
            var leftDegrees = BoneDegrees(avatar, eyes.leftEye, degrees);
            var rightDegrees = BoneDegrees(avatar, eyes.rightEye, degrees);

            foreach (var look in new[] { eyes.eyesLookingUp, eyes.eyesLookingDown, eyes.eyesLookingLeft, eyes.eyesLookingRight })
            {
                look.left = Widen(straight.left, look.left, leftDegrees);
                look.right = Widen(straight.right, look.right, rightDegrees);
            }
        }

        /// <summary>
        /// Turns further in the same direction, but never less than the avatar already allows.
        /// </summary>
        private static Quaternion Widen(Quaternion straight, Quaternion look, float degrees)
        {
            var turn = Quaternion.Inverse(straight) * look;

            // The same rotation can also be written as the long way around
            if (turn.w < 0)
            {
                turn = new Quaternion(-turn.x, -turn.y, -turn.z, -turn.w);
            }

            turn.ToAngleAxis(out var angle, out var axis);

            var hasDirection = angle >= SmallestTurn;

            if (!hasDirection || angle >= degrees) return look;

            return straight * Quaternion.AngleAxis(degrees, axis);
        }

        /// <summary>
        /// How far the bone has to turn for the mesh to turn this much.
        /// Eyes weighted at 0.5 only move half as far as the bone.
        /// </summary>
        private static float BoneDegrees(VRCAvatarDescriptor avatar, Transform eye, float degrees)
        {
            var weight = EyeWeight(avatar, eye);

            if (weight <= SmallestWeight) return degrees;

            return Mathf.Max(degrees, Mathf.Min(degrees / weight, MostDegrees));
        }

        /// <summary>How firmly the mesh follows an eye bone, from 0 to 1.</summary>
        private static float EyeWeight(VRCAvatarDescriptor avatar, Transform eye)
        {
            var strongest = 0f;

            foreach (var renderer in avatar.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (renderer.sharedMesh == null) continue;

                var isEyeBone = FindEyeBones(renderer, eye);

                if (!isEyeBone.Contains(true)) continue;

                foreach (var weights in renderer.sharedMesh.boneWeights)
                {
                    strongest = Mathf.Max(strongest, EyeWeight(weights, isEyeBone));
                }
            }

            return strongest;
        }

        /// <summary>For each bone of the mesh, whether it is the eye bone or inside it.</summary>
        public static bool[] FindEyeBones(SkinnedMeshRenderer renderer, Transform eye)
        {
            return renderer.bones.Select(bone => bone != null && bone.IsChildOf(eye)).ToArray();
        }

        /// <summary>How firmly one point of the mesh follows an eye bone, from 0 to 1.</summary>
        public static float EyeWeight(BoneWeight weights, bool[] isEyeBone)
        {
            float WeightOf(int bone, float weight) => bone < isEyeBone.Length && isEyeBone[bone] ? weight : 0;

            return WeightOf(weights.boneIndex0, weights.weight0)
                + WeightOf(weights.boneIndex1, weights.weight1)
                + WeightOf(weights.boneIndex2, weights.weight2)
                + WeightOf(weights.boneIndex3, weights.weight3);
        }
    }
}
