using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;
using UnnamedUiToolkit;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    /// <summary>Shows the mappings that a build would make.</summary>
    internal sealed class MappingPreview : VisualElement
    {
        private const float LabelSpace = 4;

        private readonly FaceTrackingToVRChatNative Settings;
        private readonly VisualElement Content = new();

        // Kept here, so a new preview opens the same parts again
        private bool AreDetailsShown;
        private bool AreMappingsShown;

        public MappingPreview(SerializedObject serializedSettings)
        {
            Settings = (FaceTrackingToVRChatNative)serializedSettings.targetObject;

            Add(new Button(Create) { text = "Preview mappings" });
            Add(Content);

            // The preview no longer matches the settings
            this.TrackSerializedObjectValue(serializedSettings, _ => Content.Clear());
        }

        private void Create()
        {
            var avatar = Settings.GetComponentInParent<VRCAvatarDescriptor>(true);

            // The status above already says that it has to be on an avatar
            if (avatar == null) return;

            var scan = new AnimatorScan(avatar);

            parent.Q<SetupStatusView>().Update(avatar, scan);
            Show(avatar, FaceTrackingConversion.Analyse(avatar, Settings, scan));
        }

        private void Show(VRCAvatarDescriptor avatar, ConversionResult result)
        {
            var messages = new MessageList();

            messages.Show(CreateMessages(avatar, result));

            Content.Clear();
            Content.Add(messages);

            AddDetails(result);
            AddMappings(result);

            // Made now, so the button doesn't keep every animator that was read in memory
            var report = result.Report();

            Content.Add(new Button(() => EditorGUIUtility.systemCopyBuffer = report) { text = "Copy report" });
        }

        private static List<InspectorMessage> CreateMessages(VRCAvatarDescriptor avatar, ConversionResult result)
        {
            var messages = result.Warnings
                .Select(warning => new InspectorMessage(warning, MessageLevel.Warning))
                .ToList();

            if (EyeTurning.IsNeeded(avatar, result))
            {
                messages.Add(new InspectorMessage(EyeTurning.Note));
            }

            return messages;
        }

        private void AddDetails(ConversionResult result)
        {
            var removed = result.Removal.Notes;
            var missing = result.NotOnAvatar;

            if (removed.Count == 0 && missing.Count == 0) return;

            var details = new Foldout { text = "Details", value = AreDetailsShown };

            details.RegisterValueChangedCallback(change => AreDetailsShown = change.newValue);

            if (removed.Count > 0)
            {
                details.Add(new HelpBox($"{ConversionResult.LeftOutTitle}:{SetupMessages.IndentedLines(removed)}", HelpBoxMessageType.Info));
            }

            if (missing.Count > 0)
            {
                details.Add(new HelpBox($"{ConversionResult.NotOnAvatarTitle}:\n{string.Join("\n", missing)}", HelpBoxMessageType.Info));
            }

            Content.Add(details);
        }

        private void AddMappings(ConversionResult result)
        {
            var title = $"{result.Mappings.Count} mappings, {result.Meshes.Count} mesh(es)";
            var mappings = new Foldout { text = title, value = AreMappingsShown };

            mappings.RegisterValueChangedCallback(change => AreMappingsShown = change.newValue);

            foreach (var mapping in result.Mappings)
            {
                mappings.Add(CreateRow(mapping));
            }

            Content.Add(mappings);
        }

        private static VisualElement CreateRow(ShapeMapping mapping)
        {
            var row = new VisualElement();

            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;

            row.Add(CreateLabel(mapping));
            row.Add(new Label($"x{mapping.Multiplier:0.##}"));

            return row;
        }

        private static Label CreateLabel(ShapeMapping mapping)
        {
            var label = new Label($"{mapping.StateText}{mapping.Key} > {mapping.Shape}") { tooltip = $"{mapping.Source} {mapping.Note}" };

            // Long names are cut instead of pushing the multiplier out of the inspector
            label.style.marginLeft = LabelSpace;
            label.style.flexGrow = 1;
            label.style.flexShrink = 1;
            label.style.flexBasis = 0;
            label.style.overflow = Overflow.Hidden;
            label.style.textOverflow = TextOverflow.Ellipsis;

            return label;
        }
    }
}
