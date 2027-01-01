using System.Collections;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Inso.Tests
{
    internal sealed class InspectorWindow : EditorWindow
    {
        public static InspectorWindow Open(Component component)
        {
            var window = CreateInstance<InspectorWindow>();

            window.position = new Rect(20, 20, 560, 760);
            window.Show();
            window.rootVisualElement.Add(new InspectorElement(new SerializedObject(component)));

            return window;
        }

        /// <summary>Lets the inspector notice changes, some parts only look for them once per second.</summary>
        public IEnumerator Wait(double seconds)
        {
            var end = EditorApplication.timeSinceStartup + seconds;

            while (EditorApplication.timeSinceStartup < end)
            {
                Repaint();

                yield return null;
            }
        }

        public static void Click(Button button)
        {
            using var submit = NavigationSubmitEvent.GetPooled();

            submit.target = button;
            button.SendEvent(submit);
        }
    }
}
