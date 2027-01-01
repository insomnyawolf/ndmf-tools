using System.Linq;
using Inso.AvatarCommon;
using Inso.FaceTracking;
using nadena.dev.modular_avatar.core;
using NUnit.Framework;
using UnityEditor.Animations;
using UnityEngine;
using static Inso.Tests.TestAnimators;

namespace Inso.Tests.FaceTracking
{
    public class SetupDetectionTests : FaceTrackingTest
    {
        [Test]
        public void EditorOnlyCopyDoesNotHideTheOneInUse()
        {
            var controller = ControllerWith(ShapeBlend(JawInput, "JawOpen"), JawInput);
            var parked = AddMergeAnimator("Parked", controller);
            var live = AddMergeAnimator("Live", controller);

            parked.tag = "EditorOnly";

            var found = new AnimatorScan(Avatar).Controllers.Single(input => input.Asset == controller);

            Assert.AreSame(live.transform, found.Owner);
        }

        [Test]
        public void ConverterThatIsSwitchedOnIsUsed()
        {
            var second = AddChildWith<FaceTrackingToVRChatNative>("Second");

            Converter.enabled = false;

            Assert.AreSame(second, SetupDetection.ActiveConverter(Avatar));
        }

        [Test]
        public void ExtraControllersAreAddedWithoutRepeatingAny()
        {
            var small = ControllerWith(ShapeBlend(JawInput, "JawOpen"), JawInput);
            var full = CreateFullSetup();

            small.name = "Small";
            full.name = "Full";
            AddMergeAnimator("Small", small);
            AddMergeAnimator("Full", full);

            Assert.AreEqual(new[] { "Full" }, ChosenNames());

            Converter.controllers = new() { small, full, null, small };

            Assert.AreEqual(new[] { "Full", "Small" }, ChosenNames());
        }

        [Test]
        public void ObjectWithoutAMeshIsNotARenderer()
        {
            AddChild("Bone");

            Assert.IsTrue(AvatarSearch.FindRenderer(Avatar, Outfit.transform, "Bone") == null);
        }

        private string[] ChosenNames()
        {
            return SetupDetection.ChooseInputs(new AnimatorScan(Avatar), Converter).Select(input => input.Asset.name).ToArray();
        }

        /// <summary>Enough inputs and shapes to be found without being on the list.</summary>
        internal static AnimatorController CreateFullSetup()
        {
            var shapeNames = new[]
            {
                "JawOpen", "JawLeft", "JawRight", "MouthClosed", "TongueOut", "NoseSneerLeft", "NoseSneerRight",
                "CheekPuffLeft", "CheekPuffRight", "EyeWideLeft", "EyeWideRight",
            };

            var parameters = shapeNames.Select(name => $"FT/v2/{name}").ToArray();
            var shapes = shapeNames.Select(name => ($"FT/v2/{name}", (Motion)Shape(FacePath, name, 100))).ToArray();

            return ControllerWith(Direct(shapes), parameters);
        }
    }
}
