using System.Collections.Generic;
using Inso.AvatarCommon;
using UnnamedUiToolkit;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    internal static class SetupMessages
    {
        public static List<InspectorMessage> Create(VRCAvatarDescriptor avatar, FaceTrackingToVRChatNative settings, SetupStatus status)
        {
            var messages = new List<InspectorMessage>();
            var excluded = AvatarSearch.EditorOnlyParent(settings.transform);

            if (excluded != null)
            {
                messages.Add(new InspectorMessage(ConversionWarnings.LeftOut(settings, excluded), MessageLevel.Error));
            }

            if (status.PossibleMods.Count > 0)
            {
                messages.Add(new InspectorMessage($"{string.Join(", ", status.PossibleMods)} is converted because it is under Extra Controllers. "
                    + "If it is a mod, such as emotes, take it off that list: mods are kept by themselves."));
            }

            var problem = FindProblem(avatar, settings, status);

            if (problem != null)
            {
                messages.Add(new InspectorMessage(problem, MessageLevel.Warning));
            }
            else if (excluded == null)
            {
                messages.Add(new InspectorMessage(Ready(status)));
            }

            return messages;
        }

        /// <summary>
        /// Why this component converts nothing, or null. An EditorOnly parent has its own message.
        /// </summary>
        private static string FindProblem(VRCAvatarDescriptor avatar, FaceTrackingToVRChatNative settings, SetupStatus status)
        {
            if (status.Setups.Count == 0) return ConversionWarnings.NothingFound(avatar);
            if (!settings.enabled) return "This component is switched off, so nothing is converted.";
            if (AvatarSearch.IsLeftOut(settings)) return null;

            var active = SetupDetection.ActiveConverter(avatar);

            if (active == null || active == settings) return null;

            return $"The converter on '{active.name}' is used instead of this one. An avatar needs only one, so remove the other.";
        }

        private static string Ready(SetupStatus status)
        {
            var setups = "Ready. Converted to native face tracking at build time, your scene is not changed:" + IndentedLines(status.Setups);

            var mods = status.Mods.Count == 0
                ? "No face tracking mods detected."
                : "Face tracking mods that keep working:" + IndentedLines(status.Mods);

            return setups + "\n" + mods;
        }

        public static string IndentedLines(IEnumerable<string> lines) => "\n\t" + string.Join("\n\t", lines);
    }
}
