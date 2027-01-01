using System.Linq;
using Inso.FaceTracking;
using NUnit.Framework;

namespace Inso.Tests.FaceTracking
{
    public class SourceTests
    {
        [TestCase("JawOpenOSCm_Proxy", "JawOpen")]
        [TestCase("OSCm/Proxy/FT/v2/JawOpen", "JawOpen")]
        [TestCase("OSCm_Proxy", null)]
        public void SmoothedNamesAreRecognized(string parameter, string expectedSource)
        {
            Assert.AreEqual(expectedSource, VrcftSources.Match(parameter)?.Name);
        }

        [Test]
        public void CombinedValuesMatchVrcft()
        {
            const string sad = "- (max(MouthFrownRight, MouthStretchRight) + max(MouthFrownLeft, MouthStretchLeft)) * 0.5";

            Assert.AreEqual("max(EyeWideRight, EyeWideLeft)", VrcftSources.All["EyeWide"].Expression);
            StringAssert.EndsWith(sad, VrcftSources.All["SmileSad"].Expression);
        }

        [TestCase("EyesY", "Eye_Left_Up", "EyeLookUpLeft")]
        [TestCase("EyesX", "Eye_Left_Right", "EyeLookInLeft")]
        [TestCase("EyesX", "EyeLookOutRight", "EyeLookOutRight")]
        public void EyeShapesStayWithTheirEye(string source, string shapeName, string expectedKey)
        {
            var direction = VrcftSources.All[source].Directions[0];

            Assert.AreEqual(expectedKey, string.Join(",", ShapeNames.KeysFor(direction, shapeName)));
        }

        /// <summary>It is read from inside the SDK, so an update can break it.</summary>
        [Test]
        public void ShapeNamesOfTheSdkAreFound()
        {
            Assert.IsTrue(ShapeNames.HasOtherNames);
        }
    }
}
