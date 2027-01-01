using System.Collections.Generic;
using System.Linq;
using Inso.FaceTracking;
using nadena.dev.modular_avatar.core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.ScriptableObjects;
using static Inso.Tests.TestAnimators;
using Object = UnityEngine.Object;

namespace Inso.Tests.FaceTracking
{
    public class RemovalTests : AvatarTest
    {
        private const string OldParameter = "Sensitivity";
        private const string ModParameter = "Hat";

        private RemovalSteps Steps;

        [SetUp]
        public void CreateSteps() => Steps = new RemovalSteps();

        [Test]
        public void AttachedAnimatorGoesWithItsMergeAnimator()
        {
            var merge = AddMergeWithAttachedAnimator(AddChild("FT"));
            var owner = merge.gameObject;

            Steps.Components.Add(merge);
            Apply();

            Assert.AreEqual(1, owner.GetComponents<Component>().Length, "Only the transform stays");
        }

        [Test]
        public void AnimatorOfTheAvatarAlwaysStays()
        {
            var merge = AddMergeWithAttachedAnimator(Root);

            Steps.Components.Add(merge);
            Apply();

            Assert.IsTrue(merge == null);
            Assert.IsTrue(Root.GetComponent<Animator>() != null);
        }

        [Test]
        public void EmptyMenuIsRemovedWhenOnlyADisabledInstallerUsesIt()
        {
            var installer = AddInstaller("Old", TestMenus.WithToggles(OldParameter));
            var mod = AddInstaller("Mod", TestMenus.WithToggles(ModParameter));

            mod.installTargetMenu = installer.menuToAppend;
            mod.enabled = false;

            Steps.Rules.Old.Add(OldParameter);
            Apply();

            Assert.IsTrue(installer == null);
        }

        [Test]
        public void EmptyMenuStaysWhenAModInstallsIntoIt()
        {
            var installer = AddInstaller("Old", TestMenus.WithToggles(OldParameter));
            var mod = AddInstaller("Mod", TestMenus.WithToggles(ModParameter));

            mod.installTargetMenu = installer.menuToAppend;

            Steps.Rules.Old.Add(OldParameter);
            Apply();

            Assert.AreSame(mod.installTargetMenu, installer.menuToAppend);
            Assert.IsEmpty(installer.menuToAppend.controls);
        }

        [Test]
        public void MenuInsideItselfIsCleaned()
        {
            Steps.Rules.Old.Add(OldParameter);
            Steps.Rules.Needed.Add(ModParameter);

            var files = new MenuFileCleanup(Steps.Rules, new ModularAvatarMenuInstaller[0]);
            var mixed = files.Clean(TestMenus.InsideItself(ModParameter, OldParameter), false);
            var oldMenu = TestMenus.InsideItself(OldParameter);
            var usedMenu = TestMenus.InsideItself(ModParameter);

            Assert.AreEqual(new[] { "Self", ModParameter }, TestMenus.Names(mixed));
            Assert.AreSame(mixed, mixed.controls[0].subMenu);
            Assert.IsTrue(files.BecameEmpty(oldMenu, files.Clean(oldMenu, false)));
            Assert.AreSame(usedMenu, files.Clean(usedMenu, false));
        }

        [Test]
        public void VrcFuryIsRemovedOnlyWhenItsMenuIsOld()
        {
            var old = TestVrcFury.AddFullController(
                AddChild("Old menu"), TestMenus.WithToggles(OldParameter), TestMenus.Parameters(OldParameter));

            var mod = TestVrcFury.AddFullController(
                AddChild("Mod menu"), TestMenus.WithToggles(OldParameter, ModParameter), TestMenus.Parameters(ModParameter));

            Steps.Rules.Old.Add(OldParameter);
            Apply();

            Assert.IsTrue(old == null);
            Assert.IsTrue(mod != null);
        }

        [Test]
        public void VrcFuryMenuThatEndsUpEmptyIsRemoved()
        {
            var component = TestVrcFury.AddFullController(
                AddChild("Fury"), TestMenus.WithToggles(OldParameter), TestMenus.Parameters(OldParameter, ModParameter));

            Steps.Trims.Add(component);
            Steps.Rules.Needed.Add(ModParameter);
            Apply();

            using var data = new SerializedObject(component);

            Assert.AreEqual(0, data.FindProperty("content.menus").arraySize);
            Assert.AreEqual(1, data.FindProperty("content.prms").arraySize);
        }

        [Test]
        public void TrimmedMenuKeepsEveryParameterItNames()
        {
            var menu = TestMenus.WithToggles(ModParameter, "Dead");
            var parameters = TestMenus.Parameters(ModParameter, "Smooth", "Dead");

            menu.controls[0].subParameters = new[] { new VRCExpressionsMenu.Control.Parameter { name = "Smooth" } };

            var component = TestVrcFury.AddFullController(AddChild("Fury"), menu, parameters);

            Steps.Trims.Add(component);
            Steps.Rules.Needed.Add(ModParameter);
            Apply();

            using var data = new SerializedObject(component);

            var keptMenu = (VRCExpressionsMenu)data.FindProperty(TestVrcFury.MenuPath).objectReferenceValue;
            var keptList = (VRCExpressionParameters)data.FindProperty(TestVrcFury.ParametersPath).objectReferenceValue;

            Assert.AreEqual(new[] { ModParameter }, TestMenus.Names(keptMenu));
            Assert.AreEqual(new[] { ModParameter, "Smooth" }, keptList.parameters.Select(parameter => parameter.name).ToArray());
            Assert.AreEqual(3, parameters.parameters.Length, "The original must not change");
        }

        /// <summary>The menu of a mod can be in the same component as the old tracking.</summary>
        [Test]
        public void ComponentThatAlsoHoldsAModIsOnlyTrimmed()
        {
            var oldController = ControllerWith(null, "FT/v2/JawOpen");
            var modController = ControllerWith(Blend(ModParameter, Move("Ear", 0), Move("Ear", 1)), ModParameter);
            var component = TestVrcFury.AddFullController(
                AddChild("Fury"), TestMenus.WithToggles(ModParameter, "Dead"), TestMenus.Parameters(ModParameter, "Dead"));

            TestVrcFury.SetControllers(component, oldController);
            AddChildWith<ModularAvatarMergeAnimator>("Mod").animator = modController;
            PlanAndApply(oldController);

            Assert.IsTrue(component != null);

            using var data = new SerializedObject(component);

            var keptMenu = (VRCExpressionsMenu)data.FindProperty(TestVrcFury.MenuPath).objectReferenceValue;

            Assert.AreEqual(0, data.FindProperty("content.controllers").arraySize);
            Assert.AreEqual(new[] { ModParameter }, TestMenus.Names(keptMenu));
        }

        /// <summary>EchoFT has its tracking and its gestures in the same component.</summary>
        [Test]
        public void ComponentWithOtherAnimatorsOnlyLosesWhatIsOld()
        {
            const string unknown = "Unknown";

            var oldController = ControllerWith(null, OldParameter, "FT/v2/JawOpen");
            var modController = ControllerWith(Blend(ModParameter, Move("Ear", 0), Move("Ear", 1)), ModParameter);
            var component = TestVrcFury.AddFullController(
                AddChild("Fury"),
                TestMenus.WithToggles(OldParameter, ModParameter, unknown),
                TestMenus.Parameters(OldParameter, "FT/v2/JawOpen", ModParameter, unknown));

            TestVrcFury.SetControllers(component, oldController, modController);
            PlanAndApply(oldController);

            using var data = new SerializedObject(component);

            var keptMenu = (VRCExpressionsMenu)data.FindProperty(TestVrcFury.MenuPath).objectReferenceValue;
            var keptList = (VRCExpressionParameters)data.FindProperty(TestVrcFury.ParametersPath).objectReferenceValue;

            Assert.AreEqual(1, data.FindProperty("content.controllers").arraySize);
            Assert.AreEqual(new[] { ModParameter, unknown }, TestMenus.Names(keptMenu));
            Assert.AreEqual(new[] { ModParameter, unknown }, keptList.parameters.Select(parameter => parameter.name).ToArray());
        }

        [Test]
        public void OldVrcFuryFormatKeepsItsOtherFeatures()
        {
            const string otherToggle = "KeepMe";

            var controller = ControllerWith(null, "FT/v2/JawOpen");
            var component = TestVrcFury.AddOldFormat(AddChild("Legacy"), controller, otherToggle);

            PlanAndApply(controller);

            using var data = new SerializedObject(component);

            Assert.AreEqual(1, data.FindProperty("config.features").arraySize);
            Assert.AreEqual(otherToggle, data.FindProperty("config.features.Array.data[0].toggleParam").stringValue);
        }

        private void Apply() => OldSetupRemoval.Apply(Steps, Avatar);

        /// <summary>Lets the converter decide what goes, after converting this controller.</summary>
        private void PlanAndApply(AnimatorController converted)
        {
            var result = new ConversionResult();
            var kept = new Dictionary<Object, AnimatorController>();

            OldSetupRemoval.Plan(Avatar, new AnimatorScan(Avatar), new HashSet<Object> { converted }, result, kept);
            OldSetupRemoval.Apply(result.Removal, Avatar);
        }

        private ModularAvatarMenuInstaller AddInstaller(string name, VRCExpressionsMenu menu)
        {
            var installer = AddChildWith<ModularAvatarMenuInstaller>(name);

            installer.menuToAppend = menu;

            return installer;
        }

        private static ModularAvatarMergeAnimator AddMergeWithAttachedAnimator(GameObject owner)
        {
            if (!owner.TryGetComponent<Animator>(out _))
            {
                owner.AddComponent<Animator>();
            }

            var merge = owner.AddComponent<ModularAvatarMergeAnimator>();

            merge.deleteAttachedAnimator = true;

            return merge;
        }
    }
}
