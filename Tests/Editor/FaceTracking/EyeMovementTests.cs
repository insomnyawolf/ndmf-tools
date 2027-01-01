using System.Linq;
using Inso.FaceTracking;
using NUnit.Framework;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using EyeRotations = VRC.SDK3.Avatars.Components.VRCAvatarDescriptor.CustomEyeLookSettings.EyeRotations;

namespace Inso.Tests.FaceTracking
{
    public class EyeMovementTests : AvatarTest
    {
        private const float AllowedDegrees = 10;
        private const float Tolerance = 0.1f;

        [TestCase(1, 20, 20)]
        [TestCase(0.5f, 20, 40, Description = "The mesh only moves half as far as the bone")]
        [TestCase(0.5f, 60, 90, Description = "Never further than 90")]
        [TestCase(1, 5, AllowedDegrees, Description = "Never less than the avatar allows")]
        public void BoneTurnsUntilTheEyeIsThere(float weight, float wantedDegrees, float expectedDegrees)
        {
            CreateEyes(weight);

            EyeMovement.Widen(Avatar, wantedDegrees);

            var look = Avatar.customEyeLookSettings.eyesLookingUp;

            Assert.AreEqual(expectedDegrees, Quaternion.Angle(Quaternion.identity, look.left), Tolerance);
            Assert.AreEqual(expectedDegrees, Quaternion.Angle(Quaternion.identity, look.right), Tolerance);
        }

        private void CreateEyes(float weight)
        {
            var head = AddChild("Head").transform;
            var leftEye = AddChild("Left eye", head.gameObject).transform;
            var rightEye = AddChild("Right eye", head.gameObject).transform;

            AddEyeMesh(head, leftEye, weight);
            AddEyeMesh(head, rightEye, weight);

            Avatar.enableEyeLook = true;
            Avatar.customEyeLookSettings = new VRCAvatarDescriptor.CustomEyeLookSettings
            {
                leftEye = leftEye,
                rightEye = rightEye,
                eyesLookingStraight = LookUp(0),
                eyesLookingUp = LookUp(AllowedDegrees),
                eyesLookingDown = LookUp(-AllowedDegrees),
                eyesLookingLeft = LookUp(0),
                eyesLookingRight = LookUp(0),
            };
        }

        /// <summary>The rest of the weight goes to the head.</summary>
        private void AddEyeMesh(Transform head, Transform eye, float weight)
        {
            var renderer = AddMesh(eye.name + " mesh");
            var mesh = renderer.sharedMesh;
            var boneWeight = new BoneWeight { boneIndex0 = 0, weight0 = weight, boneIndex1 = 1, weight1 = 1 - weight };

            mesh.boneWeights = Enumerable.Repeat(boneWeight, mesh.vertexCount).ToArray();
            mesh.bindposes = new[] { Matrix4x4.identity, Matrix4x4.identity };
            renderer.bones = new[] { eye, head };
        }

        private static EyeRotations LookUp(float degrees)
        {
            var rotation = Quaternion.Euler(-degrees, 0, 0);

            return new EyeRotations { linked = true, left = rotation, right = rotation };
        }
    }
}
