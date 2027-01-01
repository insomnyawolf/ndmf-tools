using System.Linq;
using Inso.Optimization;
using NUnit.Framework;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Dynamics.Contact.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;
using VRC.SDKBase;
using ValueType = VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionParameters.ValueType;

namespace Inso.Tests.Optimization
{
    public class ParameterReductionTests : AvatarTest
    {
        private const string Removed = "removed";
        private const string Unsynced = "unsynced";

        [SetUp]
        public void CreateSamples()
        {
            SetFx(ReductionSamples.CreateController());
            Avatar.customExpressions = true;
            Avatar.expressionsMenu = ReductionSamples.CreateMenu();
            Avatar.expressionParameters = ReductionSamples.CreateParameters();

            AddContact("Proximity");
            AddContact("ContactOnly");
            AddChildWith<VRCPhysBone>("Tail").parameter = "Tail";
        }

        [TestCase("Unused", Removed)]
        [TestCase("MenuOnly", Unsynced)]
        [TestCase("ContactOnly", Unsynced)]
        [TestCase("Outfit", "Int 3")]
        [TestCase("IntSwitch", "Bool 1")]
        [TestCase("IntCompared", "Int 5")]
        [TestCase("IntRandom", "Int 2")]
        [TestCase("IntAdded", "Int 8")]
        [TestCase("IntFromApp", "Int 8")]
        [TestCase("IntFull", "Int 8")]
        [TestCase("Radial", "Float 7 unsigned")]
        [TestCase("Proximity", "Float 7 unsigned")]
        [TestCase("Tail_Stretch", "Float 7 unsigned")]
        [TestCase("Puppet", "Float 8")]
        [TestCase("Animated", "Float 8")]
        [TestCase("AppTime", "Float 7 unsigned")]
        [TestCase("AppLoop", "Float 8")]
        [TestCase("AppBlend", "Float 7 unsigned")]
        [TestCase("AppSigned", "Float 8")]
        [TestCase("AppSpeed", "Float 8")]
        [TestCase("AppCopied", "Float 8")]
        [TestCase("AppAbove", "Float 7 unsigned")]
        [TestCase("AppBelow", "Float 8")]
        [TestCase("PuppetAbove", "Float 7 unsigned")]
        [TestCase("FloatSwitch", "Bool 1")]
        [TestCase("OwnFormat", "Float 4")]
        [TestCase("BehaviourRead", "Bool 1")]
        [TestCase("SyncedLayer", "Float 7 unsigned")]
        public void SafeOptionsReduce(string parameter, string expected)
        {
            Reduce(new ParameterReductionConfig { IsLosslessEnabled = true, IsImperceptibleEnabled = true });

            Assert.AreEqual(expected, Describe(parameter));
        }

        [Test]
        public void OriginalListDoesNotChange()
        {
            var original = Avatar.expressionParameters;
            var originalCost = original.CalcTotalCost();

            Reduce(new ParameterReductionConfig { IsLosslessEnabled = true, IsImperceptibleEnabled = true });

            Assert.AreNotSame(original, Avatar.expressionParameters);
            Assert.AreEqual(originalCost, original.CalcTotalCost());
            Assert.Less(Avatar.expressionParameters.CalcTotalCost(), originalCost);
        }

        [TestCase("Outfit", "Int 3")]
        [TestCase("Radial", "Float 8")]
        [TestCase("FloatSwitch", "Float 8")]
        public void LosslessLeavesDecimalsAlone(string parameter, string expected)
        {
            Reduce(new ParameterReductionConfig { IsLosslessEnabled = true });

            Assert.AreEqual(expected, Describe(parameter));
        }

        [TestCase("Unused", "Float 7 unsigned")]
        [TestCase("Outfit", "Int 8")]
        [TestCase("Radial", "Float 7 unsigned")]
        public void ImperceptibleOnlyChangesDecimals(string parameter, string expected)
        {
            Reduce(new ParameterReductionConfig { IsImperceptibleEnabled = true });

            Assert.AreEqual(expected, Describe(parameter));
        }

        /// <summary>The default animators of VRChat read this one, and we can't look inside them.</summary>
        [Test]
        public void ParametersOfTheDefaultAnimatorsAreKept()
        {
            Avatar.customizeAnimationLayers = false;
            Reduce(new ParameterReductionConfig { IsLosslessEnabled = true, IsImperceptibleEnabled = true });

            Assert.AreEqual("Int 8", Describe("VRCEmote"));
        }

        [TestCase("Tail_Stretch", Unsynced)]
        [TestCase("Tail_Angle", Unsynced)]
        [TestCase("Touch", "Bool 1")]
        public void PhysBonesCanStopSyncing(string parameter, string expected)
        {
            AddLocalValues();
            Reduce(new ParameterReductionConfig { IsPhysBoneSyncDisabled = true });

            Assert.AreEqual(expected, Describe(parameter));
        }

        [TestCase("Tail_Stretch", "Float 8")]
        [TestCase("Touch", Unsynced)]
        [TestCase("Touch_SenderVelocityX", Unsynced)]
        [TestCase("Touch_Other", "Float 8")]
        [TestCase("TouchLocal", "Bool 1")]
        [TestCase("TouchPartlyLocal", "Bool 1")]
        [TestCase("TouchLocalSender", "Bool 1")]
        [TestCase("TouchOthersOnly", Unsynced)]
        [TestCase("TouchAndMenu", "Bool 1")]
        [TestCase("TouchAndDriver", "Bool 1")]
        [TestCase("Animated", "Float 8")]
        public void ContactsCanStopSyncing(string parameter, string expected)
        {
            AddLocalValues();
            Reduce(new ParameterReductionConfig { IsContactSyncDisabled = true });

            Assert.AreEqual(expected, Describe(parameter));
        }

        /// <summary>Adds values that every player's game can calculate by itself, and some that only look like it.</summary>
        private void AddLocalValues()
        {
            const string localTag = "OnlyOnMyScreen";

            AddContact("Touch").advancedParameters = ContactReceiver.AdvancedParameter.SenderVelocity;
            AddContact("TouchLocal").localOnly = true;
            AddContact("TouchPartlyLocal");
            AddContact("TouchPartlyLocal").localOnly = true;
            AddContact("TouchLocalSender").collisionTags.Add(localTag);
            AddContact("TouchAndMenu");
            AddContact("TouchAndDriver");
            AddContact("Animated");

            var othersOnly = AddContact("TouchOthersOnly");

            othersOnly.collisionTags.Add(localTag);
            othersOnly.allowSelf = false;

            var sender = AddChildWith<VRCContactSender>("Local sender");

            sender.localOnly = true;
            sender.collisionTags.Add(localTag);

            Avatar.expressionsMenu.controls.Add(TestMenus.Toggle("TouchAndMenu"));

            // PhysBones stop syncing even when something else sets them too
            Avatar.expressionsMenu.controls.Add(TestMenus.Toggle("Tail_Angle"));

            AddLocalParameters();
        }

        private void AddLocalParameters()
        {
            var bools = new[] { "Touch", "TouchLocal", "TouchPartlyLocal", "TouchLocalSender", "TouchOthersOnly", "TouchAndMenu", "TouchAndDriver" };
            var floats = new[] { "Tail_Angle", "Touch_SenderVelocityX", "Touch_Other" };

            Avatar.expressionParameters.parameters = Avatar.expressionParameters.parameters
                .Concat(bools.Select(name => ReductionSamples.CreateParameter(name, ValueType.Bool, 1)))
                .Concat(floats.Select(name => ReductionSamples.CreateParameter(name, ValueType.Float, 8)))
                .ToArray();

            var driver = ScriptableObject.CreateInstance<VRCAvatarParameterDriver>();

            driver.parameters.Add(new VRC_AvatarParameterDriver.Parameter
            {
                name = "TouchAndDriver",
                type = VRC_AvatarParameterDriver.ChangeType.Set,
                value = 1,
            });

            var state = BuiltFx().layers[0].stateMachine.AddState("Local values");

            state.motion = ReductionSamples.CreateTree(bools.Concat(floats).ToArray());
            state.behaviours = new StateMachineBehaviour[] { driver };
        }

        private VRCContactReceiver AddContact(string parameter)
        {
            var receiver = AddChildWith<VRCContactReceiver>(parameter);

            receiver.parameter = parameter;

            return receiver;
        }

        private void Reduce(ParameterReductionConfig settings) => ExpressionParameterReducer.Apply(Avatar, settings);

        private string Describe(string name)
        {
            var parameter = Avatar.expressionParameters.FindParameter(name);

            if (parameter == null) return Removed;
            if (!parameter.networkSynced) return Unsynced;

            var sign = parameter.flippedRepresentation ? " unsigned" : "";

            return $"{parameter.valueType} {parameter.GetBitWidthByType()}{sign}";
        }
    }
}
