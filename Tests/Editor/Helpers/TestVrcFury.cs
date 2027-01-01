using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.ScriptableObjects;

namespace Inso.Tests
{
    /// <summary>
    /// Creates VRCFury components without needing it to compile.
    /// The tests that use it are skipped in projects without VRCFury.
    /// </summary>
    internal static class TestVrcFury
    {
        private const string ComponentName = "VF.Model.VRCFury";
        private const string FullControllerName = "VF.Model.Feature.FullController";

        public const string MenuPath = "content.menus.Array.data[0].menu.objRef";
        public const string ParametersPath = "content.prms.Array.data[0].parameters.objRef";

        /// <summary>A Full Controller with only a menu and a parameter list.</summary>
        public static MonoBehaviour AddFullController(GameObject owner, VRCExpressionsMenu menu, VRCExpressionParameters parameters)
        {
            var component = AddEmpty(owner);

            component.GetType().GetField("content").SetValue(component, CreateFullController());

            Change(component, data =>
            {
                data.FindProperty("content.menus").arraySize = 1;
                data.FindProperty("content.prms").arraySize = 1;
            });

            Change(component, data =>
            {
                data.FindProperty(MenuPath).objectReferenceValue = menu;
                data.FindProperty(ParametersPath).objectReferenceValue = parameters;
            });

            return component;
        }

        public static void SetControllers(MonoBehaviour component, params RuntimeAnimatorController[] controllers)
        {
            Change(component, data => data.FindProperty("content.controllers").arraySize = controllers.Length);

            Change(component, data =>
            {
                for (var i = 0; i < controllers.Length; i++)
                {
                    data.FindProperty($"content.controllers.Array.data[{i}].controller.objRef").objectReferenceValue = controllers[i];
                }
            });
        }

        /// <summary>The format of old VRCFury versions, which could hold several features.</summary>
        public static MonoBehaviour AddOldFormat(GameObject owner, RuntimeAnimatorController controller, string toggleOfSecondFeature)
        {
            const string first = "config.features.Array.data[0]";
            const string second = "config.features.Array.data[1]";

            var component = AddEmpty(owner);

            Change(component, data => data.FindProperty("config.features").arraySize = 2);

            Change(component, data =>
            {
                data.FindProperty(first).managedReferenceValue = CreateFullController();
                data.FindProperty(second).managedReferenceValue = CreateFullController();
            });

            Change(component, data =>
            {
                data.FindProperty(first + ".controllers").arraySize = 1;
                data.FindProperty(second + ".toggleParam").stringValue = toggleOfSecondFeature;
            });

            Change(component, data =>
            {
                data.FindProperty(first + ".controllers.Array.data[0].controller.objRef").objectReferenceValue = controller;
            });

            return component;
        }

        private static MonoBehaviour AddEmpty(GameObject owner) => (MonoBehaviour)owner.AddComponent(FindType(ComponentName));

        private static object CreateFullController() => Activator.CreateInstance(FindType(FullControllerName), nonPublic: true);

        private static void Change(MonoBehaviour component, Action<SerializedObject> change)
        {
            using var data = new SerializedObject(component);

            change(data);
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Type FindType(string name)
        {
            var type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType(name))
                .FirstOrDefault(type => type != null);

            if (type == null)
            {
                Assert.Ignore("VRCFury is not in this project.");
            }

            return type;
        }
    }
}
