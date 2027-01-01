using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using UnnamedUiToolkit;

namespace Inso.Core
{
    /// <summary>
    /// The band that makes our components easy to spot.
    /// The toolkit finds it by itself, there is nothing to register.
    /// </summary>
    internal sealed class InsoHeaderDrawer : AttributeDrawer<InsoHeaderAttribute>
    {
        // Without an icon until there is one we like. To use it, uncomment this, CreateIcon and the line that adds it
        // /// <summary>The guid of the image, because the package can be in Assets or in Packages.</summary>
        // private const string IconGuid = "";
        //
        // private const float IconSize = 40;

        private const float StripeWidth = 4;

        // Smaller differences are only rounding
        private const float SmallestGap = 0.5f;

        // Based on the tail of my avatar this is a tiny easter egg i guess \:D/
        // The colors of the Manuka tail, from the root to the tips.
        // The band has its own background, so these work with the light and the dark theme
        private static readonly Color Fur = new Color32(0x50, 0x50, 0x51, 0xFF);
        private static readonly Color Purple = new Color32(0xC1, 0x9B, 0xFF, 0xFF);
        private static readonly Color Tip = new Color32(0xE2, 0xDC, 0xEB, 0xFF);

        // The glow of the tail, without the extra brightness it has on the avatar
        private static readonly Color Glow = new Color32(0xFF, 0x59, 0x47, 0xFF);

        public override VisualElement Before(InsoHeaderAttribute header, DrawContext context)
        {
            var band = new VisualElement();

            band.style.flexDirection = FlexDirection.Row;
            band.style.alignItems = Align.Center;
            band.style.backgroundColor = Fur;
            band.style.borderLeftColor = Glow;
            band.style.borderLeftWidth = StripeWidth;
            band.style.paddingTop = 6;
            band.style.paddingBottom = 6;
            band.style.paddingLeft = 8;
            band.style.paddingRight = 12;
            band.style.marginBottom = 6;

            // band.Add(CreateIcon());
            band.Add(CreateTexts(header));
            band.RegisterCallback<GeometryChangedEvent>(_ => FillWidth(band));

            return band;
        }

        // private static VisualElement CreateIcon()
        // {
        //     var path = AssetDatabase.GUIDToAssetPath(IconGuid);
        //
        //     var icon = new Image
        //     {
        //         image = AssetDatabase.LoadAssetAtPath<Texture2D>(path),
        //         scaleMode = ScaleMode.ScaleToFit
        //     };
        //
        //     icon.style.width = IconSize;
        //     icon.style.height = IconSize;
        //     icon.style.flexShrink = 0;
        //     icon.style.marginRight = 8;
        //
        //     return icon;
        // }

        private static VisualElement CreateTexts(InsoHeaderAttribute header)
        {
            var texts = new VisualElement();

            // Long texts wrap instead of making the band wider than the inspector
            texts.style.flexGrow = 1;
            texts.style.flexShrink = 1;
            texts.style.flexBasis = 0;

            var title = CreateLabel(header.Title, Purple);

            title.style.fontSize = 16;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            texts.Add(title);

            if (!string.IsNullOrEmpty(header.Description))
            {
                texts.Add(CreateLabel(header.Description, Tip));
            }

            return texts;
        }

        private static Label CreateLabel(string text, Color color)
        {
            var label = new Label(text);

            label.style.color = color;
            label.style.whiteSpace = WhiteSpace.Normal;

            return label;
        }

        /// <summary>The inspector keeps space free at its sides, and the band has to cover it.</summary>
        private static void FillWidth(VisualElement band)
        {
            var inspector = band.GetFirstAncestorOfType<InspectorElement>();

            if (inspector == null) return;

            var leftGap = band.worldBound.xMin - inspector.worldBound.xMin;
            var rightGap = inspector.worldBound.xMax - band.worldBound.xMax;

            // Changing a margin leads back here, so stop once it fits
            if (Mathf.Abs(leftGap) > SmallestGap)
            {
                band.style.marginLeft = band.resolvedStyle.marginLeft - leftGap;
            }

            if (Mathf.Abs(rightGap) > SmallestGap)
            {
                band.style.marginRight = band.resolvedStyle.marginRight - rightGap;
            }
        }
    }
}
