using UnityEngine.UIElements;
using UnnamedUiToolkit;

namespace Inso.BlendshapeSync
{
    /// <summary>Shows what will be synced below the settings.</summary>
    internal sealed class SyncMatchesDrawer : TypeDrawer<AutomaticBlendshapeSync>
    {
        public override VisualElement After(AutomaticBlendshapeSync automaticSync, DrawContext context) => new SyncMatchesView(automaticSync);
    }
}
