using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Inso.FaceTracking;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Inso.Tests.FaceTracking
{
    public class InspectorTests : FaceTrackingTest
    {
        // The status and the preview look for changes once per second
        private const double RefreshSeconds = 1.3;

        private InspectorWindow Window;

        private VisualElement Content => Window.rootVisualElement;
        private MappingPreview Preview => Content.Q<MappingPreview>();
        private Foldout Mappings => Preview.Query<Foldout>().Last();

        [SetUp]
        public void OpenInspector()
        {
            SetFx(SetupDetectionTests.CreateFullSetup());
            Window = InspectorWindow.Open(Converter);
            Undo.IncrementCurrentGroup();
        }

        [TearDown]
        public void CloseInspector() => Window.Close();

        [UnityTest]
        public IEnumerator PartsAreInOrder()
        {
            yield return Window.Wait(RefreshSeconds);

            var elements = Content.Query<VisualElement>().ToList();

            int Find(Predicate<VisualElement> isWanted) => elements.FindIndex(isWanted);

            var places = new[]
            {
                Find(element => element is Label { text: "Face Tracking to VRChat Native" }),
                Find(element => element is HelpBox help && help.text.Contains("experimental")),
                Find(element => element is SetupStatusView),
                Find(element => element.name == nameof(Converter.eyeMovement)),
                Find(element => element is MappingPreview),
            };

            Assert.GreaterOrEqual(places.Min(), 0, "Something is missing");
            CollectionAssert.IsOrdered(places);
            StringAssert.Contains("Ready", ReadStatus());
        }

        [UnityTest]
        public IEnumerator PreviewListsTheMappingsBelowTheDetails()
        {
            yield return Window.Wait(RefreshSeconds);

            Assert.AreEqual(0, CountRows());

            ClickPreview();

            Assert.Greater(CountRows(), 0);
            Assert.IsFalse(Mappings.value, "It has to start closed");
        }

        [UnityTest]
        public IEnumerator ChangingASettingClearsThePreview()
        {
            yield return Window.Wait(RefreshSeconds);

            ClickPreview();
            Mappings.value = true;

            yield return ChangeEyeMovement(1.5f);

            Assert.AreEqual(0, CountRows());

            ClickPreview();

            Assert.Greater(CountRows(), 0);
            Assert.IsTrue(Mappings.value, "It has to stay open");

            Undo.PerformUndo();

            yield return Window.Wait(RefreshSeconds);

            Assert.AreEqual(0, CountRows());
        }

        [UnityTest]
        public IEnumerator ProblemsAreReported()
        {
            yield return Window.Wait(RefreshSeconds);

            Converter.enabled = false;

            yield return Window.Wait(RefreshSeconds);

            StringAssert.Contains("switched off", ReadStatus());

            Converter.transform.SetParent(null);

            yield return Window.Wait(RefreshSeconds);

            StringAssert.Contains("inside an avatar", ReadStatus());

            ClickPreview();

            Assert.AreEqual(0, CountRows());
        }

        private IEnumerator ChangeEyeMovement(float movement)
        {
            Undo.RecordObject(Converter, "Change the eye movement");
            Converter.eyeMovement = movement;

            yield return Window.Wait(RefreshSeconds);
        }

        private void ClickPreview()
        {
            var button = Preview.Query<Button>().Where(button => button.text == "Preview mappings").First();

            InspectorWindow.Click(button);
        }

        private int CountRows() => Preview.Query<Label>().Where(label => label.text.Contains(" > ")).ToList().Count;

        private string ReadStatus()
        {
            IEnumerable<HelpBox> messages = Content.Q<SetupStatusView>().Query<HelpBox>().ToList();

            return string.Join("\n", messages.Select(message => message.text));
        }
    }
}
