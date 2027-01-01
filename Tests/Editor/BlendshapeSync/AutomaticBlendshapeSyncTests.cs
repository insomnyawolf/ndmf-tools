using System.Linq;
using Inso.BlendshapeSync;
using nadena.dev.modular_avatar.core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static Inso.Tests.TestAnimators;

namespace Inso.Tests.BlendshapeSync
{
    public class AutomaticBlendshapeSyncTests : AvatarTest
    {
        private SkinnedMeshRenderer Body;
        private SkinnedMeshRenderer Shirt;
        private AutomaticBlendshapeSync AutomaticSync;

        [SetUp]
        public void CreateClothes()
        {
            Body = AddMesh("Body", "Waist", "Chest", "Smile");
            Shirt = AddMesh("Shirt", "Waist", "Chest", "Sleeves");
            AutomaticSync = AddChildWith<AutomaticBlendshapeSync>("Sync");
            AutomaticSync.SourceMeshes.Add(new AvatarObjectReference(Body.gameObject));
        }

        [Test]
        public void ShapesWithTheSameNameMatch()
        {
            Assert.AreEqual(new[] { "Shirt.Waist", "Shirt.Chest" }, FindMatches());
        }

        [Test]
        public void IgnoredShapesAndMeshesAreLeftAlone()
        {
            var shoes = AddMesh("Shoes", "Waist");

            AutomaticSync.IgnoredBlendshapes.Add("Chest");
            AutomaticSync.IgnoredMeshes.Add(new AvatarObjectReference(shoes.gameObject));

            Assert.AreEqual(new[] { "Shirt.Waist" }, FindMatches());
        }

        [Test]
        public void ShapesSyncedByHandAreLeftAlone()
        {
            AddSyncByHand("Waist");

            Assert.AreEqual(new[] { "Shirt.Chest" }, FindMatches());
        }

        /// <summary>Clothes made for another avatar often have these.</summary>
        [Test]
        public void SyncByHandToAMissingShapeDoesNotCount()
        {
            AddSyncByHand("Missing", localShape: "Waist");

            Assert.AreEqual(new[] { "Shirt.Waist", "Shirt.Chest" }, FindMatches());
        }

        [Test]
        public void FirstSourceWithTheShapeWins()
        {
            var head = AddMesh("Head", "Smile", "Blink");
            var mask = AddMesh("Mask", "Smile", "Blink");

            AutomaticSync.SourceMeshes.Add(new AvatarObjectReference(head.gameObject));

            var matches = BlendshapeMatcher.FindAll(Root).Where(match => match.Target == mask).ToList();

            Assert.AreSame(Body, matches.Single(match => match.ShapeName == "Smile").Source);
            Assert.AreSame(head, matches.Single(match => match.ShapeName == "Blink").Source);
        }

        [Test]
        public void MeshesLeftOutOfTheBuildAreIgnored()
        {
            Shirt.tag = "EditorOnly";

            Assert.IsEmpty(FindMatches());
        }

        [Test]
        public void AnimationsMoveTheClothesToo()
        {
            SetFx(ControllerWith(Shape("Body", "Waist", 40)));
            Build();

            var animatedObjects = BuiltFx().animationClips
                .SelectMany(clip => AnimationUtility.GetCurveBindings(clip))
                .Where(binding => binding.propertyName == "blendShape.Waist")
                .Select(binding => binding.path)
                .Distinct();

            CollectionAssert.AreEquivalent(new[] { "Body", "Shirt" }, animatedObjects);
            Assert.IsTrue(AutomaticSync == null);
        }

        private string[] FindMatches()
        {
            return BlendshapeMatcher.FindAll(Root).Select(match => $"{match.Target.name}.{match.ShapeName}").ToArray();
        }

        private void AddSyncByHand(string sourceShape, string localShape = "")
        {
            var binding = new BlendshapeBinding
            {
                ReferenceMesh = new AvatarObjectReference(Body.gameObject),
                Blendshape = sourceShape,
                LocalBlendshape = localShape,
            };

            Shirt.gameObject.AddComponent<ModularAvatarBlendshapeSync>().Bindings.Add(binding);
        }
    }
}
