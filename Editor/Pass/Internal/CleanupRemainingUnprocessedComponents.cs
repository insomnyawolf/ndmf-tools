using nadena.dev.ndmf;
using UnityEngine;

public class CleanupRemainingUnprocessedComponents : PassCore<CleanupRemainingUnprocessedComponents>
{
    protected override void Main(BuildContext context)
    {
        foreach (var component in GetComponentsInChildren<InsoComponentBase>())
        {
            Object.DestroyImmediate(component);
        }
    }
}
