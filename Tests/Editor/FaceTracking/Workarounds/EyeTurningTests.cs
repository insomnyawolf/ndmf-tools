using System.Linq;
using Inso.FaceTracking;
using NUnit.Framework;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using VRC.SDK3.Avatars.Components;
using static Inso.Tests.TestAnimators;

namespace Inso.Tests.FaceTracking
{
    public class EyeTurningTests : FaceTrackingTest
    {
        private const float Tolerance = 0.1f;
        private const string LookShape = "EyeLookUpLeft";
        private const float Range = EyeMovement.NormalDegrees;

        [TestCase(0.5f, false, true)]
        [TestCase(0.5f, true, false, Description = "The look shape already moves the eyeballs")]
        [TestCase(1, false, true, Description = "VRChat also turns firmly attached eyes too little")]
        [TestCase(0, false, false, Description = "The eyes don't follow any bone")]
        public void EyeTurningIsOnlyNeededWhenNoShapeMovesTheEyes(float weight, bool doesShapeMoveEyes, bool isExpected)
        {
            CreateEyes(weight, doesShapeMoveEyes ? new[] { LookShape } : new string[0]);

            var result = new ConversionResult();

            result.Mappings.Add(new ShapeMapping { Key = LookShape, Shape = LookShape, Multiplier = 1 });

            Assert.AreEqual(isExpected, EyeTurning.IsNeeded(Avatar, result));
        }

        [TestCase(0.7f, 0, Range, 0)]
        [TestCase(-0.35f, 0, -Range / 2, 0)]
        [TestCase(1, 0, Range, 0, Description = "Never further than the range")]
        [TestCase(0.7f, 0.7f, Range * 0.75f, Range * 0.75f, Description = "Less far in the corners")]
        [TestCase(0.7f, -0.35f, Range * 0.875f, -Range * 0.375f, Description = "Looking down takes little away")]
        [TestCase(0.7f, 0, Range * 1.5f, 0, 1.5f, Description = "The user can make them turn further")]
        public void BuiltAnimatorTurnsTheEyeballs(float x, float y, float expectedRight, float expectedUp, float movement = 1)
        {
            CreateEyes(0.5f);

            var eye = Avatar.customEyeLookSettings.leftEye;

            // Rigs point their bones in any direction
            eye.localRotation = Quaternion.Euler(-90, 30, 0);

            SetFx(ControllerWith(null));
            AddMergeAnimator("Old face", SetupDetectionTests.CreateFullSetup(), pathRoot: Root).layerType = VRCAvatarDescriptor.AnimLayerType.FX;
            Converter.eyeMovement = movement;

            var straight = eye.rotation;

            Build();
            PlayFx(("Inso/EyeTurning/LeftX", x), ("Inso/EyeTurning/Y", y));

            var direction = eye.GetChild(0).rotation * Quaternion.Inverse(straight) * Vector3.forward;
            var right = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            var up = Mathf.Asin(direction.y) * Mathf.Rad2Deg;

            Assert.AreEqual(expectedRight, right, 1);
            Assert.AreEqual(expectedUp, up, 1);
            Assert.AreEqual(VRCAvatarDescriptor.CustomEyeLookSettings.EyeGazeMode.FaceTracking, Avatar.customEyeLookSettings.eyeGazeMode);
        }

        [TestCase(0.1f, Range, Range, Description = "The iris stays visible at the full range")]
        [TestCase(0.4f, 25.2f, 16.7f)]
        [TestCase(0.8f, 12.3f, 8.3f, Description = "Twice as deep, so half as far")]
        public void DeepEyesTurnLess(float depth, float expectedSideways, float expectedUpDown)
        {
            CreateEyes(1);

            var eyes = Avatar.customEyeLookSettings;

            eyes.leftEye.localPosition = Vector3.left / 2;
            eyes.rightEye.localPosition = Vector3.right / 2;

            foreach (var renderer in Root.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = renderer.sharedMesh;

                mesh.vertices = mesh.vertices.Select(point => new Vector3(point.x, point.y, depth)).ToArray();
            }

            var range = EyeTurning.FindRange(Avatar, eyes.leftEye, eyes.rightEye);

            Assert.AreEqual(expectedSideways, range.x, Tolerance);
            Assert.AreEqual(expectedUpDown, range.y, Tolerance);
        }

        [TestCase(true, false, true)]
        [TestCase(false, true, true, Description = "The old templates wanted Eye Look switched off")]
        [TestCase(false, false, false, Description = "Eyes that never moved stay still")]
        public void EyesThatMovedBeforeKeepMoving(bool isEyeLookEnabled, bool hasOldRotation, bool isExpected)
        {
            CreateEyes(1);
            Avatar.enableEyeLook = isEyeLookEnabled;

            if (hasOldRotation)
            {
                AddMergeAnimator("Old eyes", CreateOldRotation(), pathRoot: Root);
            }

            var result = Convert(SetupDetectionTests.CreateFullSetup());

            Assert.AreEqual(isExpected, EyeTurning.IsNeeded(Avatar, result));
        }

        private static AnimatorController CreateOldRotation()
        {
            const string input = "FT/v2/EyeLeftX";
            const string muscle = "Left Eye In-Out";

            var straight = Clip("", typeof(Animator), muscle, 0, 0);
            var turned = Clip("", typeof(Animator), muscle, 1, 1);

            return ControllerWith(Blend(input, straight, turned), input);
        }

        [Test]
        public void OnlyTheEyeballGetsAttachedToItsBone()
        {
            const float skinWeight = 0.1f;

            CreateEyes(0.5f);

            var eye = Avatar.customEyeLookSettings.leftEye;
            var renderer = Root.GetComponentsInChildren<SkinnedMeshRenderer>().First(mesh => mesh.bones.Contains(eye));
            var original = renderer.sharedMesh;
            var weights = original.boneWeights;

            weights[2] = new BoneWeight { boneIndex0 = 1, weight0 = 1 - skinWeight, boneIndex1 = 0, weight1 = skinWeight };
            original.boneWeights = weights;

            EyeAttachment.Attach(Avatar, eye);

            var attached = renderer.sharedMesh.boneWeights;

            Assert.AreEqual(1, attached[0].weight0, 0.001f);
            Assert.AreEqual(1 - skinWeight, attached[2].weight0, 0.001f, "Skin around the eye stays as it was");
            Assert.AreEqual(0.5f, original.boneWeights[0].weight0, 0.001f, "The original is not changed");
        }

        private void PlayFx(params (string Name, float Value)[] parameters)
        {
            var graph = PlayableGraph.Create();
            var fx = AnimatorControllerPlayable.Create(graph, BuiltFx());

            AnimationPlayableOutput.Create(graph, "FX", Root.GetComponent<Animator>()).SetSourcePlayable(fx);

            foreach (var (name, value) in parameters)
            {
                fx.SetFloat(name, value);
            }

            graph.Evaluate(1);
            graph.Destroy();
        }

        private void CreateEyes(float weight, params string[] shapeNames)
        {
            var head = AddChild("Head").transform;
            var leftEye = AddChild("Left eye", head.gameObject).transform;
            var rightEye = AddChild("Right eye", head.gameObject).transform;

            AddEyeMesh(head, leftEye, weight, shapeNames);
            AddEyeMesh(head, rightEye, weight, shapeNames);

            Avatar.enableEyeLook = true;
            Avatar.customEyeLookSettings = new VRCAvatarDescriptor.CustomEyeLookSettings
            {
                leftEye = leftEye,
                rightEye = rightEye
            };
        }

        /// <summary>The rest of the weight goes to the head.</summary>
        private void AddEyeMesh(Transform head, Transform eye, float weight, string[] shapeNames)
        {
            var renderer = AddMesh(eye.name + " mesh", shapeNames);
            var mesh = renderer.sharedMesh;
            var boneWeight = new BoneWeight { boneIndex0 = 0, weight0 = weight, boneIndex1 = 1, weight1 = 1 - weight };

            mesh.boneWeights = Enumerable.Repeat(boneWeight, mesh.vertexCount).ToArray();
            mesh.bindposes = new[] { Matrix4x4.identity, Matrix4x4.identity };
            renderer.bones = new[] { eye, head };
        }
    }
}
