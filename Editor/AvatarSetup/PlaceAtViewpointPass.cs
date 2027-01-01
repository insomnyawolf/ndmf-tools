using Inso.Core;
using nadena.dev.ndmf;
using UnityEngine;

namespace Inso.AvatarSetup
{
    internal sealed class PlaceAtViewpointPass : PassCore<PlaceAtViewpointPass>
    {
        protected override void Main(BuildContext context)
        {
            var components = GetComponentsInChildren<PlaceAtViewpoint>();

            if (components.Length == 0) return;

            // We cache the position to improve performance because it will not change
            var position = components[0].GetViewPosition();

            foreach (var component in components)
            {
                component.SetPosition(position);

                Object.DestroyImmediate(component);
            }
        }
    }
}
