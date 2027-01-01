using nadena.dev.ndmf;
using UnityEngine;

namespace Inso.Core
{
    internal sealed class RemoveOwnComponentsPass : PassCore<RemoveOwnComponentsPass>
    {
        protected override void Main(BuildContext context)
        {
            foreach (var component in GetComponentsInChildren<InsoComponentBase>())
            {
                Object.DestroyImmediate(component);
            }
        }
    }
}
