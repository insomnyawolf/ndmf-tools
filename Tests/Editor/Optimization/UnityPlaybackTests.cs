using NUnit.Framework;
using UnityEngine;
using static Inso.Tests.TestAnimators;

namespace Inso.Tests.Optimization
{
    /// <summary>
    /// The rules for values below 0 depend on how Unity plays them.
    /// If one of these fails after a Unity update, the parameter reduction needs a change.
    /// </summary>
    public class UnityPlaybackTests : AvatarTest
    {
        private const string Parameter = "Value";

        [Test]
        public void MotionTimeBelowZeroIsZero()
        {
            CheckBelowZero(Slope("Child", isLooping: false), isTimed: true);
        }

        [Test]
        public void DirectBlendTreeBelowZeroIsZero()
        {
            CheckBelowZero(Direct((Parameter, Move("Child", 1))), isTimed: false);
        }

        [Test]
        public void BlendTreeStopsAtItsLowestThreshold()
        {
            CheckBelowZero(Blend(Parameter, Move("Child", 1), Move("Child", 3)), isTimed: false);
        }

        private void CheckBelowZero(Motion motion, bool isTimed)
        {
            var below = Measure(motion, isTimed, -0.4f);
            var zero = Measure(motion, isTimed, 0);
            var above = Measure(motion, isTimed, 0.4f);

            Assert.AreEqual(zero, below, 0.0001f);
            Assert.AreNotEqual(zero, above, "The motion has to do something");
        }

        /// <summary>Where the animator puts the object while the parameter has this value.</summary>
        private float Measure(Motion motion, bool isTimed, float value)
        {
            var controller = ControllerWith(motion, Parameter);
            var state = controller.layers[0].stateMachine.states[0].state;

            state.timeParameterActive = isTimed;
            state.timeParameter = Parameter;

            var animated = AddChild("Animated");
            var child = AddChild("Child", animated).transform;
            var animator = animated.AddComponent<Animator>();

            animator.runtimeAnimatorController = controller;
            animator.Update(0);
            animator.SetFloat(Parameter, value);
            animator.Update(0.01f);

            return child.localPosition.x;
        }
    }
}
