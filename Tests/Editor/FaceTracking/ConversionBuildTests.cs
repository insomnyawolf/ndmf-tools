using System.Linq;
using Inso.FaceTracking;
using NUnit.Framework;
using VRC.SDK3.Avatars.Components;
using static Inso.Tests.TestAnimators;

namespace Inso.Tests.FaceTracking
{
    /// <summary>The whole build, together with Modular Avatar.</summary>
    public class ConversionBuildTests : FaceTrackingTest
    {
        [SetUp]
        public void AddOldSetup()
        {
            var merge = AddMergeAnimator("Old", SetupDetectionTests.CreateFullSetup(), pathRoot: Root);

            merge.layerType = VRCAvatarDescriptor.AnimLayerType.FX;
            SetFx(ControllerWith(null));
        }

        [Test]
        public void OldSetupIsReplacedByNativeTracking()
        {
            Build();

            Assert.IsNotEmpty(Avatar.faceTrackingMeshes);
            Assert.IsNotEmpty(Avatar.faceTrackingBlendshapesSetList);
            Assert.IsFalse(HasOldTracking());
            Assert.IsTrue(Root.GetComponentInChildren<FaceTrackingToVRChatNative>(true) == null);
        }

        [Test]
        public void ConverterThatIsSwitchedOffChangesNothing()
        {
            Converter.enabled = false;
            Build();

            Assert.IsTrue(Avatar.faceTrackingMeshes == null || Avatar.faceTrackingMeshes.Count == 0);
            Assert.IsTrue(HasOldTracking());
        }

        private bool HasOldTracking() => BuiltFx().parameters.Any(parameter => parameter.name.StartsWith("FT/v2/"));
    }
}
