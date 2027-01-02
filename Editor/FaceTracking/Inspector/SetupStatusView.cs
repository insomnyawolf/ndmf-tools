using System.Collections.Generic;
using UnityEngine.UIElements;
using UnnamedUiToolkit;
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
        private readonly MessageList Messages = new();

        // Reading every animator is slow, so this is only made again when something changes
        private SetupStatus Status;

        public SetupStatusView(FaceTrackingToVRChatNative settings)
        {
            Settings = settings;
            Add(Messages);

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

            Messages.Show(CreateMessages());
        }

        private List<InspectorMessage> CreateMessages()
        {
            var avatar = Settings.GetComponentInParent<VRCAvatarDescriptor>(true);

            if (avatar == null)
            {
                return new List<InspectorMessage> { new("Put this on an object inside an avatar.", MessageLevel.Error) };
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
