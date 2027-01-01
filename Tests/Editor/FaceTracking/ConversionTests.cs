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
    public class ConversionTests : FaceTrackingTest
    {
        [Test]
        public void MeshIsFoundThroughTheRelativePathRoot()
        {
            var controller = CreateSetup();

            AddMergeAnimator("FT", controller, pathRoot: Outfit);

            var result = Convert(controller);

            Assert.IsTrue(result.Mappings.Any(mapping => mapping.Shape == "JawOpen"));
            Assert.IsEmpty(result.NotOnAvatar);
        }

        [Test]
        public void BoneBehindAToggleIsKept()
        {
            var controller = CreateSetup();

            AddMergeAnimator("FT", controller, pathRoot: Outfit);

            var result = Convert(controller);

            Assert.IsTrue(result.Unconverted[controller].Any(output => output.Property == PositionX));
        }

        [Test]
        public void BoneOnMotionTimeKeepsItsParameter()
        {
            var controller = CreateSetup();

            AddMergeAnimator("FT", controller, pathRoot: Outfit);

            var result = Convert(controller);
            var input = new AnimatorScan(Avatar).Controllers.First(input => input.Asset == controller);
            var kept = KeptLayers.Extract(Avatar, input, result.Unconverted[controller]);
            var states = kept.layers.Select(layer => layer.stateMachine.defaultState);

            Assert.IsTrue(states.Any(state => state.timeParameterActive && state.timeParameter == JawInput));
            Assert.IsTrue(kept.parameters.Any(parameter => parameter.name == JawInput));
        }

        [Test]
        public void TrackedBranchIsKeptInsteadOfAGestureBranch()
        {
            var controller = Controller("Two branches", "GestureLeftWeight", JawInput);

            AddLayer(controller, "Gesture").AddState("State").motion = Blend("GestureLeftWeight", Move("Ear", 0), Move("Ear", 5));
            AddLayer(controller, "Tracked").AddState("State").motion = Blend(JawInput, Move("Ear", 0), Move("Ear", 1));

            var input = new ConversionInput { Asset = controller, Owner = Outfit.transform, PathRoot = Outfit.transform };
            var ear = new AnimatorOutput("Ear", typeof(Transform), PositionX);
            var kept = KeptLayers.Extract(Avatar, input, new[] { ear });

            var keptTrees = kept.layers
                .Where(layer => layer.name.StartsWith("FT Unconverted"))
                .Select(layer => (BlendTree)layer.stateMachine.defaultState.motion);

            Assert.IsTrue(keptTrees.Any(tree => tree.blendParameter == JawInput));
        }

        /// <summary>EchoFT has two shapes for wide eyes, and its second layer turns the first one off.</summary>
        [Test]
        public void ShapeThatALaterLayerKeepsStillIsIgnored()
        {
            var controller = ControllerWith(ShapeBlend(JawInput, "JawOpen"), JawInput);
            var closed = Direct((JawInput, Shape(FacePath, "JawOpen", 0)), (JawInput, Shape(FacePath, OtherShape, 100)));

            AddLayer(controller, "Later").AddState("State").motion = closed;
            SetFullWeight(controller);

            // It must not bring the shape back
            Converter.useAllShapes = true;

            var result = Convert(controller);

            Assert.IsFalse(result.Mappings.Any(mapping => mapping.Shape == "JawOpen"));
            Assert.IsTrue(result.Mappings.Any(mapping => mapping.Shape == OtherShape));
            Assert.IsFalse(result.Unconverted.ContainsKey(controller));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OtherShapesAreOnlyAddedWhenAllAreUsed(bool areAllUsed)
        {
            Converter.useAllShapes = areAllUsed;

            var result = Convert(ControllerWith(ShapeBlend(JawInput, "JawOpen"), JawInput));

            Assert.IsTrue(result.Mappings.Any(mapping => mapping.Shape == "JawOpen"));
            Assert.AreEqual(areAllUsed, result.Mappings.Any(mapping => mapping.Shape == "CheekPuffLeft"));
        }

        /// <summary>EchoFT can move the eyes from the menu, and then one input moves both of them.</summary>
        [Test]
        public void StateBehindAMenuToggleDoesNotAddToTheNormalOne()
        {
            const string puppet = "PuppetActive";
            const string otherInput = "FT/v2/TongueOut";

            var controller = Controller("Puppet", JawInput, otherInput, puppet);
            var machine = AddLayer(controller, "Layer");
            var normal = machine.AddState("Normal");
            var fromMenu = machine.AddState("From menu");

            normal.motion = ShapeBlend(JawInput, "JawOpen");
            fromMenu.motion = ShapeBlend(otherInput, "JawOpen");
            Connect(normal, fromMenu, AnimatorConditionMode.Greater, 0.5f, puppet);

            var mappings = Convert(controller).Mappings.Where(mapping => mapping.Shape == "JawOpen").ToList();

            Assert.IsNotEmpty(mappings);
            Assert.IsTrue(mappings.All(mapping => mapping.Key == "JawOpen"));
        }

        private static void SetFullWeight(AnimatorController controller)
        {
            var layers = controller.layers;

            foreach (var layer in layers)
            {
                layer.defaultWeight = 1;
            }

            controller.layers = layers;
        }

        [Test]
        public void ShapeThatBarelyMovesStaysConnected()
        {
            const float weight = 0.4f;

            var motion = Blend(JawInput, Shape(FacePath, OtherShape, 0), Shape(FacePath, OtherShape, weight));
            var result = Convert(ControllerWith(motion, JawInput));
            var mapping = result.Mappings.First(mapping => mapping.Key == "JawOpen" && mapping.Shape == OtherShape);

            Assert.IsTrue(mapping.IsEnabled);
            Assert.Greater(mapping.Multiplier, 0);
        }

        [Test]
        public void BitsOfABinaryParameterFollowTheValue()
        {
            var bits = Direct(
                ("JawOpen1", Shape(FacePath, "JawOpen", 33)),
                ("JawOpen2", Shape(FacePath, "JawOpen", 67)));

            var result = Convert(ControllerWith(bits, "JawOpen1", "JawOpen2"));
            var mapping = result.Mappings.First(mapping => mapping.Key == "JawOpen" && mapping.Shape == "JawOpen");

            Assert.IsNull(mapping.Curve);
            Assert.AreEqual(1, mapping.Multiplier, 0.0001f);
        }

        [Test]
        public void ShapeThatIsAlwaysZeroIsIgnored()
        {
            const string jawLeft = "FT/v2/JawLeft";

            var controller = ControllerWith(ShapeBlend(JawInput, "JawOpen"), JawInput, jawLeft);

            AddLayer(controller, "Zero").AddState("State").motion = ShapeBlend(jawLeft, OtherShape, weight: 0);

            var result = Convert(controller);

            Assert.IsFalse(result.Unconverted.ContainsKey(controller));
            Assert.IsFalse(result.Mappings.Any(mapping => mapping.Shape == OtherShape));
        }

        [Test]
        public void FirstStepOfALongTongueUsesTheFirstHalf()
        {
            const string step = "TongueLongStep1";

            var result = Convert(ControllerWith(ShapeBlend(step, OtherShape), step));

            Assert.AreEqual("min(1, TongueOut * 2)", result.Mappings.First(mapping => mapping.Shape == OtherShape).Curve);
        }

        /// <summary>Two systems on the same shape would fight over it.</summary>
        [Test]
        public void ShapeBehindAToggleIsNotConverted()
        {
            var tree = Direct(
                ("Menu", ShapeBlend(JawInput, "JawOpen")),
                ("One", ShapeBlend(JawInput, OtherShape)));

            var controller = ControllerWith(tree, "Menu", "One", JawInput);

            SetDefault(controller, "One", 1);

            var result = Convert(controller);

            Assert.IsTrue(result.Unconverted.ContainsKey(controller));
            Assert.IsFalse(result.Mappings.Any(mapping => mapping.Shape == "JawOpen"));
            Assert.IsTrue(result.Mappings.Any(mapping => mapping.Shape == OtherShape));
        }

        /// <summary>In one animator the jaw moves the shape alone, in the other it needs a second input.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void StrongestMappingOfTwoAnimatorsIsKept(bool isStrongestFirst)
        {
            const string mouthInput = "FT/v2/MouthClosed";

            var strong = ControllerWith(ShapeBlend(JawInput, "JawOpen"), JawInput);

            var limitedByMouth = Direct((mouthInput, Shape(FacePath, "JawOpen", 30)));
            var weak = ControllerWith(Direct((JawInput, limitedByMouth)), JawInput, mouthInput);

            var result = isStrongestFirst ? Convert(strong, weak) : Convert(weak, strong);
            var mapping = result.Mappings.First(mapping => mapping.Key == "JawOpen" && mapping.Shape == "JawOpen");

            Assert.AreEqual(1, mapping.Multiplier, 0.0001f);
            Assert.IsNull(mapping.Curve);
        }

        [TestCase(0.7f, 1.4286f)]
        [TestCase(1, 1)]
        public void StraightResponseUsesABlendshapeSet(float inputAtFull, float expectedMultiplier)
        {
            var controller = ControllerWith(BlendThatEndsAt(inputAtFull), JawInput);
            var result = Convert(controller);

            NativeFaceTracking.Create(Avatar, result, Converter);

            var mapping = result.Mappings.First(mapping => mapping.Key == "JawOpen" && mapping.Shape == "JawOpen");

            Assert.IsNull(mapping.Curve);
            Assert.AreEqual(expectedMultiplier, mapping.Multiplier, 0.01f);
        }

        [Test]
        public void CurveAboveFullStrengthWarns()
        {
            var bent = Blend(JawInput, Shape(FacePath, "JawOpen", 0), ShapeBlend(JawInput, "JawOpen", weight: 200));
            var result = Convert(ControllerWith(bent, JawInput));

            Assert.IsTrue(result.Mappings.Any(mapping => mapping.Curve != null && mapping.Multiplier > 1));
            Assert.IsTrue(result.Warnings.Any(warning => warning.Contains("past 100%")));
        }

        [Test]
        public void SecondNativeComponentWarns()
        {
            AddChildWith<ModularAvatarNativeFT>("Other FT");

            var result = Convert(ControllerWith(ShapeBlend(JawInput, "JawOpen"), JawInput));

            Assert.IsTrue(result.Warnings.Any(warning => warning.Contains("Other FT")));
        }

        [Test]
        public void ExtraControllerIsReplacedByItsOtherLayers()
        {
            var controller = ControllerWith(Blend(JawInput, Shape("Face", "JawOpen", 0), Shape("Face", "JawOpen", 100)), JawInput);

            AddLayer(controller, "Ear").AddState("State").motion = Clip("Ear", typeof(Transform), PositionX, 0, 1);

            var merge = AddMergeAnimator("FT", controller, pathRoot: Outfit);
            var result = Convert(controller);

            NativeFaceTracking.Create(Avatar, result, Converter);
            OldSetupRemoval.Apply(result.Removal, Avatar);

            var left = (AnimatorController)merge.animator;

            Assert.IsTrue(result.Mappings.Any(mapping => mapping.Shape == "JawOpen"));
            Assert.IsEmpty(result.Mods.Mods);
            Assert.AreNotSame(controller, left);
            Assert.AreEqual(new[] { "Ear" }, left.layers.Select(layer => layer.name).ToArray());
        }

        /// <summary>A shape, an ear behind a toggle that is off, and an ear on motion time.</summary>
        private static AnimatorController CreateSetup()
        {
            var controller = Controller("Setup", JawInput, "EarsFollow", "On");

            SetDefault(controller, "On", 1);

            AddLayer(controller, "Main").AddState("State").motion = Direct(
                ("On", Blend(JawInput, Shape("Face", "JawOpen", 0), Shape("Face", "JawOpen", 100))),
                ("EarsFollow", Blend(JawInput, Move("Ear", 0), Move("Ear", 1))));

            var timed = AddLayer(controller, "Time").AddState("State");

            timed.motion = Clip("Ear", typeof(Transform), "m_LocalPosition.y", 0, 1);
            timed.timeParameterActive = true;
            timed.timeParameter = JawInput;

            return controller;
        }

        /// <summary>Rises straight, and is already at full strength before the end of the input.</summary>
        private static BlendTree BlendThatEndsAt(float inputAtFull)
        {
            var tree = ShapeBlend(JawInput, "JawOpen");
            var children = tree.children;

            children[1].threshold = inputAtFull;
            tree.children = children;

            return tree;
        }
    }
}
