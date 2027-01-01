using nadena.dev.ndmf;
using VRC.SDK3.Avatars.Components;

namespace Inso.Optimization
{
    internal sealed class ReduceParametersPass : Pass<ReduceParametersPass>
    {
        protected override void Execute(BuildContext context)
        {
            var settings = context.GetState<BuildOptions>().Parameters;

            if (!settings.IsAnythingEnabled) return;
            if (!context.AvatarRootObject.TryGetComponent<VRCAvatarDescriptor>(out var avatar)) return;

            ExpressionParameterReducer.Apply(avatar, settings);
        }
    }
}
