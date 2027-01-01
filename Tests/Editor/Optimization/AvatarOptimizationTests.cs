using System.Linq;
using Inso.Optimization;
using nadena.dev.ndmf;
using NUnit.Framework;

namespace Inso.Tests.Optimization
{
    public class AvatarOptimizationTests : AvatarTest
    {
        [Test]
        public void NewComponentsDoNothing()
        {
            var optimization = AddChildWith<AvatarOptimization>("Optimization");

            Assert.IsFalse(optimization.AnimatorConfig.IsAnythingEnabled);
            Assert.IsFalse(optimization.ParameterConfig.IsAnythingEnabled);
        }

        [Test]
        public void RecommendedOptionsAreOnlyTheSafeOnes()
        {
            var optimization = AddChildWith<AvatarOptimization>("Optimization");
            var animator = optimization.AnimatorConfig;
            var parameters = optimization.ParameterConfig;

            animator.DeleteUselessBindings = true;
            animator.ClearEmptyLayers = true;
            animator.DeleteCombinerBypassStates = true;
            parameters.IsPhysBoneSyncDisabled = true;
            parameters.IsContactSyncDisabled = true;

            optimization.UseRecommended();

            Assert.IsTrue(animator.ForceNoLoopOneFrameAnimation);
            Assert.IsTrue(animator.DeduplicateEmptyAnimations);
            Assert.IsTrue(animator.DeleteUnreachableStates);
            Assert.IsTrue(parameters.IsLosslessEnabled);
            Assert.IsTrue(parameters.IsImperceptibleEnabled);

            Assert.IsFalse(animator.DeleteUselessBindings);
            Assert.IsFalse(animator.ClearEmptyLayers);
            Assert.IsFalse(animator.DeleteCombinerBypassStates);
            Assert.IsFalse(parameters.IsPhysBoneSyncDisabled);
            Assert.IsFalse(parameters.IsContactSyncDisabled);

            optimization.TurnEverythingOff();

            Assert.IsFalse(animator.IsAnythingEnabled || parameters.IsAnythingEnabled);
        }

        [Test]
        public void SeveralComponentsStopTheBuildAndSayWhereTheyAre()
        {
            Root.AddComponent<AvatarOptimization>();
            AddChildWith<AvatarOptimization>("Deep", AddChild("Clothes"));

            var messages = ErrorReport.CaptureErrors(Build)
                .Select(error => error.TheError.ToMessage())
                .ToArray();

            Assert.IsTrue(messages.Any(IsAboutBoth), string.Join("\n", messages));
        }

        private static bool IsAboutBoth(string message)
        {
            return message.Contains("only one is allowed") && message.Contains("the avatar itself") && message.Contains("'Clothes/Deep'");
        }
    }
}
