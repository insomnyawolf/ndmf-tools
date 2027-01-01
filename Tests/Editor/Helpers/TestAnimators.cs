using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.TestTools;

namespace Inso.Tests
{
    internal static class TestAnimators
    {
        public const string PositionX = "m_LocalPosition.x";

        public static AnimatorController Controller(string name, params string[] floatParameters)
        {
            // Unity logs harmless errors about animators that are not saved as a file
            LogAssert.ignoreFailingMessages = true;

            var controller = new AnimatorController { name = name };

            foreach (var parameter in floatParameters)
            {
                controller.AddParameter(parameter, AnimatorControllerParameterType.Float);
            }

            return controller;
        }

        /// <summary>One layer with one state that plays the motion.</summary>
        public static AnimatorController ControllerWith(Motion motion, params string[] floatParameters)
        {
            var controller = Controller("Controller", floatParameters);

            AddLayer(controller, "Layer").AddState("State").motion = motion;

            return controller;
        }

        public static AnimatorStateMachine AddLayer(AnimatorController controller, string name)
        {
            controller.AddLayer(name);

            return controller.layers.Last().stateMachine;
        }

        public static void SetDefault(AnimatorController controller, string parameterName, float value)
        {
            var parameters = controller.parameters;

            parameters.First(parameter => parameter.name == parameterName).defaultFloat = value;
            controller.parameters = parameters;
        }

        /// <summary>Goes from one value to the other in a second.</summary>
        public static AnimationClip Clip(string path, Type type, string property, float from, float to)
        {
            var clip = new AnimationClip { name = $"{path} {property} {from} to {to}" };
            var binding = EditorCurveBinding.FloatCurve(path, type, property);

            AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Linear(0, from, 1, to));

            return clip;
        }

        public static AnimationClip Shape(string path, string shapeName, float weight)
        {
            return Clip(path, typeof(SkinnedMeshRenderer), $"blendShape.{shapeName}", weight, weight);
        }

        public static AnimationClip Move(string path, float place)
        {
            return Clip(path, typeof(Transform), PositionX, place, place);
        }

        /// <summary>Moves the object from 1 to 2.</summary>
        public static AnimationClip Slope(string path, bool isLooping)
        {
            var clip = Clip(path, typeof(Transform), PositionX, 1, 2);

            SetLooping(clip, isLooping);

            return clip;
        }

        public static void SetLooping(AnimationClip clip, bool isLooping)
        {
            var settings = AnimationUtility.GetAnimationClipSettings(clip);

            settings.loopTime = isLooping;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
        }

        /// <summary>Plays one motion at 0 and the other at 1.</summary>
        public static BlendTree Blend(string parameter, Motion atZero, Motion atOne)
        {
            return new BlendTree
            {
                blendType = BlendTreeType.Simple1D,
                blendParameter = parameter,
                useAutomaticThresholds = false,
                children = new[]
                {
                    new ChildMotion { motion = atZero, threshold = 0, timeScale = 1 },
                    new ChildMotion { motion = atOne, threshold = 1, timeScale = 1 },
                },
            };
        }

        /// <summary>Plays all motions, each as strong as its parameter.</summary>
        public static BlendTree Direct(params (string Parameter, Motion Motion)[] children)
        {
            return new BlendTree
            {
                blendType = BlendTreeType.Direct,
                children = children
                    .Select(child => new ChildMotion { directBlendParameter = child.Parameter, motion = child.Motion, timeScale = 1 })
                    .ToArray(),
            };
        }

        public static BlendTree Directional(
            BlendTreeType type, string parameterX, string parameterY, params (float X, float Y, Motion Motion)[] children)
        {
            return new BlendTree
            {
                blendType = type,
                blendParameter = parameterX,
                blendParameterY = parameterY,
                children = children
                    .Select(child => new ChildMotion { motion = child.Motion, position = new Vector2(child.X, child.Y), timeScale = 1 })
                    .ToArray(),
            };
        }

        public static AnimatorStateTransition Connect(
            AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold, string parameter)
        {
            var transition = from.AddTransition(to);

            transition.AddCondition(mode, threshold, parameter);

            return transition;
        }
    }
}
