using UnityEngine.UIElements;
using UnnamedUiToolkit;

namespace Inso.FaceTracking
{
    /// <summary>Shows what will be converted above the settings, and the preview of the mappings below them.</summary>
    internal sealed class ConversionPreviewDrawer : TypeDrawer<FaceTrackingToVRChatNative>
    {
        public override VisualElement Before(FaceTrackingToVRChatNative settings, DrawContext context) => new SetupStatusView(settings);

        public override VisualElement After(FaceTrackingToVRChatNative settings, DrawContext context) => new MappingPreview(context.SerializedObject);
    }
}
