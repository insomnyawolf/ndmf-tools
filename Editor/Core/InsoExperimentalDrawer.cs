using UnityEngine.UIElements;
using UnnamedUiToolkit;

namespace Inso.Core
{
    internal sealed class InsoExperimentalDrawer : AttributeDrawer<InsoExperimentalAttribute>
    {
        public override VisualElement Before(InsoExperimentalAttribute experimental, DrawContext context)
        {
            return new HelpBox(experimental.Message, HelpBoxMessageType.Warning);
        }
    }
}
