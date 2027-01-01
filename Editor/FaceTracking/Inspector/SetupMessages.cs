using System.Collections.Generic;
using Inso.AvatarCommon;
using UnityEngine.UIElements;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    internal static class SetupMessages
    {
        public static List<(string Text, HelpBoxMessageType Type)> Create(VRCAvatarDescriptor avatar, FaceTrackingToVRChatNative settings, SetupStatus status)
        {
            var messages = new List<(string, HelpBoxMessageType)>();
            var excluded = AvatarSearch.EditorOnlyParent(settings.transform);

            if (excluded != null)
            {
                messages.Add((ConversionWarnings.LeftOut(settings, excluded), HelpBoxMessageType.Error));
            }

            if (status.PossibleMods.Count > 0)
            {
                messages.Add(($"{string.Join(", ", status.PossibleMods)} is converted because it is under Extra Controllers. "
                    + "If it is a mod, such as emotes, take it off that list: mods are kept by themselves.", HelpBoxMessageType.Info));
            }

            var problem = FindProblem(avatar, settings, status);

            if (problem != null)
            {
                messages.Add((problem, HelpBoxMessageType.Warning));
            }
            else if (excluded == null)
            {
                messages.Add((Ready(status), HelpBoxMessageType.Info));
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
