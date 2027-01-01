using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Inso.AvatarSetup;
using Inso.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Inso.Tests.AvatarSetup
{
    public class BoneReferenceTests : AvatarTest
    {
        private const HumanBodyBones NoBone = HumanBodyBones.LastBone;

        private MoveComponentsTo Component;

        [SetUp]
        public void CreateSkeleton()
        {
            CreateHumanoid();
            AddChild("Feather", AddChild("Hat", Find("Head").gameObject));
            AddChild("Plain");

            Component = AddChildWith<MoveComponentsTo>("Component");
        }

        [Test]
        public void TargetIsFoundByBoneAndPath()
        {
            Component.BoneReference = HumanBodyBones.Head;
            Component.SubPath = "Hat/Feather";

            Assert.AreSame(Find("Feather"), Component.Target);
        }

        [Test]
        public void MissingPathHasNoTarget()
        {
            Component.BoneReference = HumanBodyBones.Head;
            Component.SubPath = "Hat/Missing";

            Assert.IsNull(Component.Target);
        }

        [TestCase("Plain", NoBone, "Plain")]
        [TestCase("LeftHand", HumanBodyBones.LeftHand, "")]
        [TestCase("Hat", HumanBodyBones.Head, "Hat")]
        [TestCase("Feather", HumanBodyBones.Head, "Hat/Feather")]
        [TestCase("Avatar", NoBone, BoneReferenceComponent.RootAvatarSubPath)]
        public void ChoosingATargetSavesTheClosestBone(string target, HumanBodyBones expectedBone, string expectedPath)
        {
            Component.Target = Find(target);

            Assert.AreEqual(expectedBone, Component.BoneReference);
            Assert.AreEqual(expectedPath, Component.SubPath ?? "");
            Assert.AreSame(Find(target), Component.Target);
        }

        [Test]
        public void ClearingTheTargetClearsBoth()
        {
            Component.Target = Find("Hat");
            Component.Target = null;

            Assert.IsFalse(Component.HasBone);
            Assert.IsFalse(Component.HasPath);
            Assert.IsNull(Component.Target);
        }

        [Test]
        public void TargetOutsideTheAvatarIsRefused()
        {
            var stranger = new GameObject("Stranger");

            try
            {
                Assert.Throws<InvalidOperationException>(() => Component.Target = stranger.transform);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(stranger);
            }
        }

        [UnityTest]
        public IEnumerator InspectorFieldFollowsTheTarget()
        {
            const double refreshSeconds = 0.5;

            var window = InspectorWindow.Open(Component);

            try
            {
                yield return window.Wait(refreshSeconds);

                var field = window.rootVisualElement.Query<ObjectField>().Where(field => field.label == "Target").First();

                Undo.IncrementCurrentGroup();
                field.value = Find("Plain");

                yield return window.Wait(refreshSeconds);

                Assert.AreEqual("Plain", Component.SubPath);

                Undo.PerformUndo();

                yield return window.Wait(refreshSeconds);

                Assert.IsNull(Component.Target);
                Assert.IsTrue(field.value == null);
            }
            finally
            {
                window.Close();
            }
        }

        private Transform Find(string name) => Root.GetComponentsInChildren<Transform>().First(transform => transform.name == name);

        /// <summary>Unity only accepts a human with all of these bones, and in a pose that makes sense.</summary>
        private void CreateHumanoid()
        {
            var bones = new List<GameObject>();

            GameObject AddBone(string name, GameObject parent, float x, float y)
            {
                var bone = AddChild(name, parent);

                bone.transform.localPosition = new Vector3(x, y);
                bones.Add(bone);

                return bone;
            }

            var hips = AddBone("Hips", Root, 0, 1);
            var spine = AddBone("Spine", hips, 0, 0.2f);

            AddBone("Head", spine, 0, 0.5f);

            foreach (var (side, direction) in new[] { ("Left", -1), ("Right", 1) })
            {
                var upperArm = AddBone(side + "UpperArm", spine, direction * 0.2f, 0.35f);
                var lowerArm = AddBone(side + "LowerArm", upperArm, direction * 0.3f, 0);

                AddBone(side + "Hand", lowerArm, direction * 0.25f, 0);

                var upperLeg = AddBone(side + "UpperLeg", hips, direction * 0.1f, -0.05f);
                var lowerLeg = AddBone(side + "LowerLeg", upperLeg, 0, -0.45f);

                AddBone(side + "Foot", lowerLeg, 0, -0.42f);
            }

            var description = new HumanDescription
            {
                human = bones.Select(CreateHumanBone).ToArray(),
                skeleton = bones.Prepend(Root).Select(CreateSkeletonBone).ToArray(),
                upperArmTwist = 0.5f,
                lowerArmTwist = 0.5f,
                upperLegTwist = 0.5f,
                lowerLegTwist = 0.5f,
                armStretch = 0.05f,
                legStretch = 0.05f,
            };

            var humanoid = AvatarBuilder.BuildHumanAvatar(Root, description);

            Assert.IsTrue(humanoid.isValid);
            Root.GetComponent<Animator>().avatar = humanoid;
        }

        private static HumanBone CreateHumanBone(GameObject bone)
        {
            return new HumanBone { boneName = bone.name, humanName = bone.name, limit = new HumanLimit { useDefaultValues = true } };
        }

        private static SkeletonBone CreateSkeletonBone(GameObject bone)
        {
            return new SkeletonBone
            {
                name = bone.name,
                position = bone.transform.localPosition,
                rotation = Quaternion.identity,
                scale = Vector3.one,
            };
        }
    }
}
