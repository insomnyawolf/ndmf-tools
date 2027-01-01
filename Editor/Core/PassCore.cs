using nadena.dev.ndmf;
using UnityEngine;

namespace Inso.Core
{
    internal abstract class PassCore<T> : Pass<T> where T : PassCore<T>, new()
    {
        protected BuildContext BuildContext;

        protected override void Execute(BuildContext context)
        {
            BuildContext = context;

            Main(context);
        }

        protected abstract void Main(BuildContext context);

        protected TComponent[] GetComponentsInChildren<TComponent>() where TComponent : Component
        {
            return BuildContext.AvatarRootObject.GetComponentsInChildren<TComponent>(includeInactive: true);
        }
    }
}
