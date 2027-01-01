using System.Linq;
using Inso.Optimization;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using static Inso.Tests.TestAnimators;

namespace Inso.Tests.Optimization
{
    public class AnimatorPassTests : AvatarTest
    {
        private AnimatorConfig Options;
        private AnimatorController Fx;

        [SetUp]
        public void AddOptions()
        {
            AddChild("Body");
            Options = AddChildWith<AvatarOptimization>("Optimization").AnimatorConfig;

            Fx = Controller("FX");
            Fx.AddParameter("Go", AnimatorControllerParameterType.Bool);
            SetFx(Fx);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OnlyOneFrameAnimationsStopLooping(bool isEnabled)
        {
            var oneFrame = OneFrame("Body");
            var moving = Slope("Body", isLooping: true);

            SetLooping(oneFrame, true);

            var machine = AddLayer(Fx, "Layer");

            machine.AddState("One frame").motion = oneFrame;
            machine.AddState("Moving").motion = moving;

            Options.ForceNoLoopOneFrameAnimation = isEnabled;
            Build();

            Assert.AreEqual(!isEnabled, IsLooping(FindBuiltState("One frame").motion));
            Assert.IsTrue(IsLooping(FindBuiltState("Moving").motion));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EmptyAnimationsAreMerged(bool isEnabled)
        {
            var machine = AddLayer(Fx, "Layer");
            var tree = Blend("Go", new AnimationClip { name = "In a tree" }, Move("Body", 1));

            Fx.RemoveParameter(0);
            Fx.AddParameter("Go", AnimatorControllerParameterType.Float);

            machine.AddState("A").motion = new AnimationClip { name = "Empty A" };
            machine.AddState("B").motion = new AnimationClip { name = "Empty B" };
            machine.AddState("Tree").motion = tree;

            Options.DeduplicateEmptyAnimations = isEnabled;
            Build();

            var first = FindBuiltState("A").motion;
            var inTree = ((BlendTree)FindBuiltState("Tree").motion).children[0].motion;

            Assert.AreEqual(isEnabled, first == FindBuiltState("B").motion);
            Assert.AreEqual(isEnabled, first == inTree);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void UnreachableStatesAreRemoved(bool isEnabled)
        {
            var machine = AddLayer(Fx, "Layer");
            var start = machine.AddState("Start");
            var next = machine.AddState("Next");
            var subMachine = machine.AddStateMachine("Sub");

            subMachine.AddState("In sub");
            Connect(start, next, AnimatorConditionMode.If, 0, "Go");
            next.AddTransition(subMachine).AddCondition(AnimatorConditionMode.If, 0, "Go");
            machine.AddState("Unreachable");
            machine.AddStateMachine("Unreachable sub").AddState("Deep");

            Options.DeleteUnreachableStates = isEnabled;
            Build();

            var built = FindBuiltLayer("Layer").stateMachine;

            Assert.AreEqual(isEnabled ? 2 : 3, built.states.Length);
            Assert.AreEqual(isEnabled ? 1 : 2, built.stateMachines.Length);
            Assert.AreEqual("Sub", built.stateMachines[0].stateMachine.name);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BindingsToMissingObjectsAreRemoved(bool isEnabled)
        {
            var clip = Move("Body", 1);
            var missing = EditorCurveBinding.FloatCurve("Gone", typeof(GameObject), "m_IsActive");
            var parameter = EditorCurveBinding.FloatCurve("", typeof(Animator), "Animated");

            AnimationUtility.SetEditorCurve(clip, missing, AnimationCurve.Constant(0, 1, 1));
            AnimationUtility.SetEditorCurve(clip, parameter, AnimationCurve.Constant(0, 1, 1));
            AddLayer(Fx, "Layer").AddState("State").motion = clip;

            Options.DeleteUselessBindings = isEnabled;
            Build();

            var names = AnimationUtility.GetCurveBindings((AnimationClip)FindBuiltState("State").motion)
                .Select(binding => binding.propertyName)
                .ToArray();

            CollectionAssert.Contains(names, PositionX);
            CollectionAssert.Contains(names, "Animated");
            Assert.AreEqual(!isEnabled, names.Contains("m_IsActive"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EmptyLayersAreRemovedButNotTheFirst(bool isEnabled)
        {
            AddLayer(Fx, "First").AddState("Nothing");
            AddLayer(Fx, "Empty").AddState("Nothing");
            AddLayer(Fx, "Used").AddState("State").motion = Move("Body", 1);

            Options.ClearEmptyLayers = isEnabled;
            Build();

            CollectionAssert.IsSupersetOf(BuiltLayerNames(), new[] { "First", "Used" });
            Assert.AreEqual(!isEnabled, BuiltLayerNames().Contains("Empty"));
        }

        /// <summary>The synced layer has no states of its own, and finds the other one by its number.</summary>
        [Test]
        public void SyncedLayersStillWorkWhenLayersAreRemoved()
        {
            AddLayer(Fx, "First").AddState("Nothing");
            AddLayer(Fx, "Empty").AddState("Nothing");

            var source = AddLayer(Fx, "Source").AddState("State");

            source.motion = Move("Body", 1);

            var synced = new AnimatorControllerLayer { name = "Synced", defaultWeight = 1, syncedLayerIndex = 2 };

            synced.SetOverrideMotion(source, Move("Body", 2));
            Fx.AddLayer(synced);

            Options.ClearEmptyLayers = true;
            Build();

            var builtSynced = FindBuiltLayer("Synced");
            var builtSource = BuiltFx().layers[builtSynced.syncedLayerIndex];

            Assert.IsFalse(BuiltLayerNames().Contains("Empty"));
            Assert.AreEqual("Source", builtSource.name);
            Assert.IsNotNull(builtSynced.GetOverrideMotion(builtSource.stateMachine.states[0].state));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CombinerBypassStatesAreRemoved(bool isEnabled)
        {
            var machine = AddLayer(Fx, "Layer");
            var real = machine.AddState("Real");
            var bypass = machine.AddState("Combiner Bypass 1");

            Connect(real, bypass, AnimatorConditionMode.If, 0, "Go");
            Connect(bypass, real, AnimatorConditionMode.IfNot, 0, "Go");

            Options.DeleteCombinerBypassStates = isEnabled;
            Build();

            Assert.AreEqual(isEnabled ? 1 : 2, FindBuiltLayer("Layer").stateMachine.states.Length);
        }

        private static AnimationClip OneFrame(string path)
        {
            var clip = new AnimationClip { name = "One frame" };
            var binding = EditorCurveBinding.FloatCurve(path, typeof(Transform), PositionX);

            AnimationUtility.SetEditorCurve(clip, binding, new AnimationCurve(new Keyframe(0, 1)));

            return clip;
        }

        private static bool IsLooping(Motion motion) => AnimationUtility.GetAnimationClipSettings((AnimationClip)motion).loopTime;

        private string[] BuiltLayerNames() => BuiltFx().layers.Select(layer => layer.name).ToArray();

        private AnimatorControllerLayer FindBuiltLayer(string name) => BuiltFx().layers.Single(layer => layer.name == name);

        private AnimatorState FindBuiltState(string name)
        {
            return FindBuiltLayer("Layer").stateMachine.states.Select(child => child.state).Single(state => state.name == name);
        }
    }
}
