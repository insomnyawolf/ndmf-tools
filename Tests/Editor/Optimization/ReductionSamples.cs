using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using VRC.SDKBase;
using static Inso.Tests.TestAnimators;
using ControlType = VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu.Control.ControlType;
using Parameter = VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionParameters.Parameter;
using ValueType = VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionParameters.ValueType;

namespace Inso.Tests.Optimization
{
    /// <summary>
    /// A parameter list, menu and animator in which every parameter is used in a different way.
    /// </summary>
    internal static class ReductionSamples
    {
        public static VRCExpressionParameters CreateParameters()
        {
            var ints = new[] { "Outfit", "IntSwitch", "IntCompared", "IntRandom", "IntAdded", "IntFromApp", "IntFull", "VRCEmote" };

            var floats = new[]
            {
                "Unused", "MenuOnly", "ContactOnly", "Radial", "Proximity", "Tail_Stretch", "Puppet", "Animated", "FloatSwitch", "SyncedLayer",
                "AppTime", "AppLoop", "AppBlend", "AppSigned", "AppSpeed", "AppCopied", "AppAbove", "AppBelow", "PuppetAbove"
            };

            var parameters = ints.Select(name => CreateParameter(name, ValueType.Int, 8))
                .Concat(floats.Select(name => CreateParameter(name, ValueType.Float, 8)))
                .Append(CreateParameter("OwnFormat", ValueType.Float, 4))
                .Append(CreateParameter("BehaviourRead", ValueType.Bool, 1));

            var list = ScriptableObject.CreateInstance<VRCExpressionParameters>();

            list.parameters = parameters.ToArray();

            return list;
        }

        public static Parameter CreateParameter(string name, ValueType type, byte bitWidth)
        {
            return new Parameter { name = name, valueType = type, bitWidth = bitWidth, networkSynced = true };
        }

        public static VRCExpressionsMenu CreateMenu()
        {
            var menu = ScriptableObject.CreateInstance<VRCExpressionsMenu>();

            // A menu that contains itself must not go on forever
            menu.controls.Add(new VRCExpressionsMenu.Control { name = "Self", type = ControlType.SubMenu, subMenu = menu });

            foreach (var value in new[] { 1, 2, 5 })
            {
                menu.controls.Add(TestMenus.Toggle("Outfit", value));
            }

            menu.controls.Add(TestMenus.Toggle("IntSwitch", 1));
            menu.controls.Add(TestMenus.Toggle("IntCompared", 1));
            menu.controls.Add(TestMenus.Toggle("IntAdded", 1));
            menu.controls.Add(TestMenus.Toggle("IntFull", 200));
            menu.controls.Add(TestMenus.Toggle("MenuOnly", 1));
            menu.controls.Add(TestMenus.Toggle("FloatSwitch", 1));
            menu.controls.Add(TestMenus.Toggle("OwnFormat", 1));
            AddPuppet(menu, ControlType.RadialPuppet, "Radial");
            AddPuppet(menu, ControlType.RadialPuppet, "Animated");
            AddPuppet(menu, ControlType.RadialPuppet, "SyncedLayer");
            AddPuppet(menu, ControlType.TwoAxisPuppet, "Puppet");
            AddPuppet(menu, ControlType.TwoAxisPuppet, "PuppetAbove");

            return menu;
        }

        private static void AddPuppet(VRCExpressionsMenu menu, ControlType type, string parameter)
        {
            menu.controls.Add(new VRCExpressionsMenu.Control
            {
                name = parameter,
                type = type,
                subParameters = new[] { new VRCExpressionsMenu.Control.Parameter { name = parameter } }
            });
        }

        public static AnimatorController CreateController()
        {
            var controller = new AnimatorController { name = "Reducer test" };

            controller.AddLayer("Conditions");
            controller.AddLayer("Synced");

            var layers = controller.layers;
            var machine = layers[0].stateMachine;
            var state = machine.AddState("State");

            foreach (var name in new[] { "Outfit", "IntSwitch", "IntRandom", "IntAdded", "IntFromApp", "IntFull" })
            {
                AddCondition(machine, state, name, AnimatorConditionMode.Equals, 1);
            }

            AddCondition(machine, state, "IntCompared", AnimatorConditionMode.Greater, 19);

            AddCondition(machine, state, "AppAbove", AnimatorConditionMode.Greater, 0);
            AddCondition(machine, state, "AppBelow", AnimatorConditionMode.Less, 0);

            AddTimedState(machine, "AppTime", isLooping: false);
            AddTimedState(machine, "AppLoop", isLooping: true);
            machine.AddState("Blend").motion = Blend("AppBlend", Move("Child", 0), Move("Child", 1));

            foreach (var name in new[] { "AppSigned", "Puppet", "Animated" })
            {
                var tree = Blend(name, Move("Child", 0), Move("Child", 1));

                SetLowestThreshold(tree, -1);
                machine.AddState(name).motion = tree;
            }

            state.speedParameterActive = true;
            state.speedParameter = "AppSpeed";
            state.motion = CreateTree("Radial", "Proximity", "Tail_Stretch", "PuppetAbove", "FloatSwitch", "OwnFormat", "AppCopied");
            state.behaviours = new StateMachineBehaviour[] { CreateDriver(), CreateAudio() };

            layers[1].syncedLayerIndex = 0;
            layers[1].SetOverrideMotion(state, CreateTree("SyncedLayer"));
            controller.layers = layers;

            return controller;
        }

        private static void AddCondition(AnimatorStateMachine machine, AnimatorState state, string parameter, AnimatorConditionMode mode, float value)
        {
            machine.AddAnyStateTransition(state).AddCondition(mode, value, parameter);
        }

        private static void AddTimedState(AnimatorStateMachine machine, string parameter, bool isLooping)
        {
            var state = machine.AddState(parameter);

            state.motion = Slope("Child", isLooping);
            state.timeParameterActive = true;
            state.timeParameter = parameter;
        }

        private static void SetLowestThreshold(BlendTree tree, float threshold)
        {
            var children = tree.children;

            children[0].threshold = threshold;
            tree.children = children;
        }

        /// <summary>Reads all of the parameters, and animates the one called "Animated".</summary>
        public static BlendTree CreateTree(params string[] parameters)
        {
            var clip = new AnimationClip { name = "Animates a parameter" };
            var binding = EditorCurveBinding.FloatCurve("", typeof(Animator), "Animated");

            AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0, 1, 1));

            return Direct(parameters.Select(parameter => (parameter, (Motion)clip)).ToArray());
        }

        private static VRCAvatarParameterDriver CreateDriver()
        {
            var driver = ScriptableObject.CreateInstance<VRCAvatarParameterDriver>();

            driver.parameters.Add(new VRC_AvatarParameterDriver.Parameter
            {
                name = "IntRandom",
                type = VRC_AvatarParameterDriver.ChangeType.Random,
                valueMin = 0,
                valueMax = 3
            });

            driver.parameters.Add(new VRC_AvatarParameterDriver.Parameter
            {
                name = "IntAdded",
                type = VRC_AvatarParameterDriver.ChangeType.Add,
                value = 1
            });

            driver.parameters.Add(new VRC_AvatarParameterDriver.Parameter
            {
                name = "NotInTheList",
                type = VRC_AvatarParameterDriver.ChangeType.Copy,
                source = "AppCopied"
            });

            return driver;
        }

        private static VRCAnimatorPlayAudio CreateAudio()
        {
            var audio = ScriptableObject.CreateInstance<VRCAnimatorPlayAudio>();

            audio.ParameterName = "BehaviourRead";

            return audio;
        }
    }
}
