using nadena.dev.ndmf;
using UnityEngine;

public abstract class PassCore<T> : Pass<T> where T : PassCore<T>, new()
{
    protected BuildContext BuildContext;
    protected InsoExtension InsoExtension;

    protected override void Execute(BuildContext context)
    {
        BuildContext = context;
        InsoExtension = context.Extension<InsoExtension>();

        Main(context);
    }

    protected abstract void Main(BuildContext context);

    protected TComponent[] GetComponentsInChildren<TComponent>() where TComponent : Component
    {
        return BuildContext.AvatarRootObject.GetComponentsInChildren<TComponent>(includeInactive: true);
    }
}
