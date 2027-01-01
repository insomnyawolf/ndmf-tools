using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Says whether the avatar is ready to be converted, and keeps that up to date.
    /// </summary>
    internal sealed class SetupStatusView : VisualElement
    {
        private const long RefreshMilliseconds = 500;

        private readonly FaceTrackingToVRChatNative Settings;

        // Reading every animator is slow, so this is only made again when something changes
        private SetupStatus Status;

        private List<(string Text, HelpBoxMessageType Type)> ShownMessages = new List<(string, HelpBoxMessageType)>();

        public SetupStatusView(FaceTrackingToVRChatNative settings)
        {
            Settings = settings;

            Refresh();
            schedule.Execute(Refresh).Every(RefreshMilliseconds);
        }

        /// <summary>
        /// Uses a newer scan of the avatar, because the animators may have been edited.
        /// </summary>
        public void Update(VRCAvatarDescriptor avatar, AnimatorScan scan)
        {
            Status = new SetupStatus(avatar, scan, Settings);
            Refresh();
        }

        private void Refresh()
        {
            // The component was deleted while its inspector is still open
            if (Settings == null) return;

            var messages = CreateMessages();

            if (messages.SequenceEqual(ShownMessages)) return;

            ShownMessages = messages;
            Clear();

            foreach (var (text, type) in messages)
            {
                Add(new HelpBox(text, type));
            }
        }

        private List<(string Text, HelpBoxMessageType Type)> CreateMessages()
        {
            var avatar = Settings.GetComponentInParent<VRCAvatarDescriptor>(true);

            if (avatar == null)
            {
                return new List<(string, HelpBoxMessageType)> { ("Put this on an object inside an avatar.", HelpBoxMessageType.Error) };
            }

            var isStatusCurrent = Status != null && Status.IsFor(avatar, Settings);

            if (!isStatusCurrent)
            {
                Status = new SetupStatus(avatar, new AnimatorScan(avatar), Settings);
            }

            return SetupMessages.Create(avatar, Settings, Status);
        }
    }
}
