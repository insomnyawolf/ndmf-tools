using System.Collections.Generic;
using System.Linq;
using Inso.FaceTracking;
using nadena.dev.modular_avatar.core;
using NUnit.Framework;
using UnityEditor.Animations;
using UnityEngine;
using static Inso.Tests.TestAnimators;

namespace Inso.Tests.FaceTracking
{
    /// <summary>Mods that switch on at an expression need less of it with native tracking.</summary>
    public class ModTriggerTests : FaceTrackingTest
    {
        private const string SmileInput = "FT/v2/SmileFrownRight";
        private const float Tolerance = 0.0001f;

        /// <summary>What a smile needs at most after easing a threshold of 0.7.</summary>
        private const float EasedSmile = 0.4f;

        [Test]
        public void OnlyFloatParametersAreFilled()
        {
            var controller = Controller("Toggle", "CheekPuffLeft");
            var layer = AddLayer(controller, "Layer");
            var off = layer.AddState("Off");
            var on = layer.AddState("On");

            // A menu toggle that happens to have the name of a tracking input
            controller.AddParameter("TongueOut", AnimatorControllerParameterType.Bool);

            var transition = Connect(off, on, AnimatorConditionMode.If, 0, "TongueOut");

            transition.AddCondition(AnimatorConditionMode.Greater, 0.5f, "CheekPuffLeft");
            AddMergeAnimator("Mod", controller);

            var result = Convert(ControllerWith(ShapeBlend(JawInput, "JawOpen"), JawInput));
            var needed = result.Removal.Rules.Needed;

            Assert.IsFalse(result.Mods.Forwards.ContainsKey("TongueOut"));
            Assert.IsTrue(result.Mods.Forwards.ContainsKey("CheekPuffLeft"));
            Assert.IsTrue(needed.Contains("TongueOut"));
            Assert.IsFalse(needed.Contains("CheekPuffLeft"));
        }

        [Test]
        public void StartAndEndThroughAMiddleStateEaseTogether()
        {
            var controller = CreateFade();
            var eased = Ease(controller);

            Assert.Less(Threshold(eased, "Idle", "Active"), EasedSmile);
            Assert.AreEqual(Threshold(eased, "Idle", "Active"), Threshold(eased, "Active", "FadeOut"), Tolerance);
            Assert.AreEqual(0.7f, Threshold(controller, "Active", "FadeOut"), Tolerance, "The original must not change");
        }

        [TestCase(1, 0.5f)]
        [TestCase(2, 0.25f)]
        public void JawOnlyChangesWithTheSensitivity(float sensitivity, float expectedThreshold)
        {
            var eased = Ease(CreateFade(), sensitivity);

            Assert.AreEqual(expectedThreshold, Threshold(eased, "Idle", "Jaw"), Tolerance);
        }

        [Test]
        public void LowSensitivityStaysReachable()
        {
            var controller = Controller("Jaw", JawInput);
            var layer = AddLayer(controller, "Layer");

            Connect(layer.AddState("Idle"), layer.AddState("Jaw"), AnimatorConditionMode.Greater, 0.6f, JawInput);

            Assert.AreEqual(0.9f, Threshold(Ease(controller, 0.5f), "Idle", "Jaw"), Tolerance);
        }

        [Test]
        public void EndEasesWhenTheMiddleStatesHaveNoCondition()
        {
            var controller = Controller("Fade in and out", SmileInput);
            var layer = AddLayer(controller, "Layer");
            var idle = layer.AddState("Idle");
            var fadeIn = layer.AddState("FadeIn");
            var active = layer.AddState("Active");
            var fadeOut = layer.AddState("FadeOut");

            Connect(idle, fadeIn, AnimatorConditionMode.Greater, 0.7f, SmileInput);
            fadeIn.AddTransition(active, defaultExitTime: true);
            Connect(active, fadeOut, AnimatorConditionMode.Less, 0.7f, SmileInput);
            fadeOut.AddTransition(idle, defaultExitTime: true);

            var eased = Ease(controller);

            Assert.Less(Threshold(eased, "Idle", "FadeIn"), EasedSmile);
            Assert.AreEqual(Threshold(eased, "Idle", "FadeIn"), Threshold(eased, "Active", "FadeOut"), Tolerance);
        }

        [Test]
        public void AnyStateEasesOnAndOffButNotALimit()
        {
            var controller = Controller("Any State", SmileInput, JawInput);
            var layer = AddLayer(controller, "Layer");

            layer.AddState("Idle");
            layer.AddAnyStateTransition(layer.AddState("On")).AddCondition(AnimatorConditionMode.Greater, 0.7f, SmileInput);
            layer.AddAnyStateTransition(layer.AddState("Off")).AddCondition(AnimatorConditionMode.Less, 0.7f, SmileInput);

            // Here the smile only keeps the jaw from triggering
            var jaw = layer.AddAnyStateTransition(layer.AddState("Jaw"));

            jaw.AddCondition(AnimatorConditionMode.Less, 0.7f, SmileInput);
            jaw.AddCondition(AnimatorConditionMode.Greater, 0.5f, JawInput);

            var transitions = Ease(controller).layers[0].stateMachine.anyStateTransitions;

            float ThresholdTo(string state) => transitions.First(transition => transition.destinationState.name == state).conditions[0].threshold;

            Assert.Less(ThresholdTo("On"), EasedSmile);
            Assert.AreEqual(ThresholdTo("On"), ThresholdTo("Off"), Tolerance);
            Assert.AreEqual(0.7f, ThresholdTo("Jaw"), Tolerance);
        }

        [Test]
        public void ClosingOneEyeKeepsItsThreshold()
        {
            const string eyelid = "LeftEyeLidExpanded";

            var controller = Controller("Wink", eyelid);
            var layer = AddLayer(controller, "Layer");

            Connect(layer.AddState("Idle"), layer.AddState("Wink"), AnimatorConditionMode.Less, 0.2f, eyelid);

            Assert.IsNull(Ease(controller, 2), "Nothing had to change");
        }

        [Test]
        public void MissingTransitionIsIgnored()
        {
            var controller = Controller("Missing", JawInput);
            var layer = AddLayer(controller, "Layer");
            var idle = layer.AddState("Idle");
            var transition = Connect(idle, layer.AddState("Jaw"), AnimatorConditionMode.Greater, 0.5f, JawInput);

            idle.transitions = new[] { transition, null };

            Assert.DoesNotThrow(() => new AnimatorProbe(controller));
            Assert.DoesNotThrow(() => Ease(controller, 2));
        }

        [Test]
        public void EyesAreTrackedForAModWithoutLookShapes()
        {
            var result = new ConversionResult { Mods = new ModPlan { References = new List<AnimatorReference>() } };

            result.Mods.Forwards["LeftEyeX"] = "EyeLookOutLeft";
            NativeFaceTracking.Create(Avatar, result, Converter);

            var native = Root.GetComponentInChildren<ModularAvatarNativeFT>();

            Assert.AreEqual(ModularAvatarNativeFT.EyeGazeOverride.FaceTracking, native.EyeGaze);
        }

        private static AnimatorController Ease(AnimatorController controller, float sensitivity = 1)
        {
            return ModTriggers.Ease(controller, sensitivity, new List<string>());
        }

        private static float Threshold(AnimatorController controller, string from, string to)
        {
            var state = controller.layers[0].stateMachine.states.First(child => child.state.name == from).state;

            return state.transitions.First(transition => transition.destinationState.name == to).conditions[0].threshold;
        }

        /// <summary>A smile that ends through another state, and a jaw next to it.</summary>
        private static AnimatorController CreateFade()
        {
            var controller = Controller("Fade", SmileInput, JawInput);
            var layer = AddLayer(controller, "Layer");
            var idle = layer.AddState("Idle");
            var active = layer.AddState("Active");
            var fadeOut = layer.AddState("FadeOut");
            var jaw = layer.AddState("Jaw");

            Connect(idle, active, AnimatorConditionMode.Greater, 0.7f, SmileInput);
            Connect(active, fadeOut, AnimatorConditionMode.Less, 0.7f, SmileInput);
            Connect(fadeOut, idle, AnimatorConditionMode.Greater, 0.5f, JawInput);
            Connect(idle, jaw, AnimatorConditionMode.Greater, 0.5f, JawInput);

            return controller;
        }
    }
}
