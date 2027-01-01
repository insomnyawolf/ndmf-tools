using UnityEngine.UIElements;
using UnnamedUiToolkit;

namespace Inso.FaceTracking
{
    internal sealed class ConversionPreviewDrawer : AttributeDrawer<ConversionPreviewAttribute>
    {
        public override VisualElement Before(ConversionPreviewAttribute attribute, DrawContext context) =>
            new SetupStatusView((FaceTrackingToVRChatNative)context.Target);

        public override VisualElement After(ConversionPreviewAttribute attribute, DrawContext context) =>
            new MappingPreview(context.SerializedObject);
    }
}
