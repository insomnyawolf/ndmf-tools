using System.Collections.Generic;
using System.Linq;
using Inso.FaceTracking;
using NUnit.Framework;
using UnityEditor.Animations;
using UnityEngine;
using static Inso.Tests.TestAnimators;

namespace Inso.Tests.FaceTracking
{
    /// <summary>The simulated blend trees have to give the same values as Unity's.</summary>
    public class AnimatorProbeTests : AvatarTest
    {
        private const float Diagonal = 0.7f;
        private const float Tolerance = 0.6f;

        [TestCase(BlendTreeType.SimpleDirectional2D)]
        [TestCase(BlendTreeType.FreeformDirectional2D)]
        public void DirectionalTreeGivesAStraightLine(BlendTreeType type)
        {
            var none = Shape("Face", "JawOpen", 0);
            var full = Shape("Face", "JawOpen", 100);

            var tree = Directional(type, "v2/TongueX", "v2/TongueY",
                (0, 0, none), (1, 0, full), (-1, 0, none), (0, 1, none), (0, -1, none),
                (Diagonal, Diagonal, none), (Diagonal, -Diagonal, none),
                (-Diagonal, Diagonal, none), (-Diagonal, -Diagonal, none));

            var probe = new AnimatorProbe(ControllerWith(tree, "v2/TongueX", "v2/TongueY"));

            foreach (var input in new[] { 0, 0.25f, 0.425f, 0.8f, 1 })
            {
                Assert.AreEqual(input * 100, JawAt(probe, input), Tolerance);
            }

            Assert.AreEqual(0, JawAt(probe, -1), Tolerance);
        }

        [Test]
        public void DirectionalTreeWorksWithTwoOppositeChildren()
        {
            var tree = Directional(BlendTreeType.SimpleDirectional2D, "v2/TongueX", "v2/TongueY",
                (0, 0, Shape("Face", "JawOpen", 0)),
                (1, 0, Shape("Face", "JawOpen", 100)),
                (-1, 0, Shape("Face", "JawOpen", 50)));

            var probe = new AnimatorProbe(ControllerWith(tree, "v2/TongueX", "v2/TongueY"));

            Assert.AreEqual(50, JawAt(probe, 0.5f), Tolerance);
            Assert.AreEqual(25, JawAt(probe, -0.5f), Tolerance);
        }

        [Test]
        public void OldEyeNamesCountAsEyeRotation()
        {
            const string leftEye = "Left Eye In-Out";

            var look = Blend("LeftEyeX", Clip("", typeof(Animator), leftEye, 0, 0), Clip("", typeof(Animator), leftEye, 1, 1));
            var probe = new AnimatorProbe(ControllerWith(look, "LeftEyeX", "RightEyeX"));

            Assert.IsTrue(SetupDetection.IsEyeRotation(probe));
        }

        private static float JawAt(AnimatorProbe probe, float tongueX)
        {
            var output = probe.Outputs.FindIndex(output => output.IsBlendshape && output.ShapeName == "JawOpen");

            return probe.Evaluate(new Dictionary<string, float> { ["TongueX"] = tongueX })[0][output];
        }
    }
}
