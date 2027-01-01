using UnityEngine.UIElements;
using UnnamedUiToolkit;

namespace Inso.BlendshapeSync
{
    internal sealed class SyncMatchesDrawer : AttributeDrawer<SyncMatchesAttribute>
    {
        public override VisualElement After(SyncMatchesAttribute attribute, DrawContext context) =>
            new SyncMatchesView((AutomaticBlendshapeSync)context.Target);
    }
}
