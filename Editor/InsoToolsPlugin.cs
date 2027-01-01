using Inso.AvatarSetup;
using Inso.BlendshapeSync;
using Inso.Core;
using Inso.FaceTracking;
using Inso.Optimization;
using nadena.dev.ndmf;
using nadena.dev.ndmf.animator;

[assembly: ExportsPlugin(typeof(Inso.InsoToolsPlugin))]

namespace Inso
{
    internal sealed class InsoToolsPlugin : Plugin<InsoToolsPlugin>
    {
        public override string DisplayName => "Inso Tools";

        private const string ModularAvatarName = "nadena.dev.modular-avatar";
        private const string RemoveEditorOnlyPassName = "nadena.dev.ndmf.system.RemoveEditorOnly";
        private const string AvatarOptimizerName = "com.anatawa12.avatar-optimizer";

        protected override void Configure()
        {
            InPhase(BuildPhase.Resolving).Run(ReadBuildOptionsPass.Instance);

            // This has to run before everything else: NDMF deletes EditorOnly objects next,
            // and Modular Avatar then swaps the controllers for copies,
            // so they could no longer be matched with the ones on the component
            InPhase(BuildPhase.Resolving)
                .Run(ConvertFaceTrackingPass.Instance)
                .BeforePass(RemoveEditorOnlyPassName)
                .BeforePlugin(ModularAvatarName);

            // The controllers stay in NDMF's editable form between our passes,
            // instead of being saved and read again each time
            InPhase(BuildPhase.Transforming).WithRequiredExtension(typeof(VirtualControllerContext), sequence =>
                sequence
                .BeforePlugin(ModularAvatarName)
                .Run(PlaceAtViewpointPass.Instance)
                .Then
                .Run(MoveComponentsToPass.Instance)
                .Then
                .Run(DynamicMenuInstallTargetPass.Instance)
                .Then
                .Run(AutomaticBlendshapeSyncPass.Instance)
                );

            // Does nothing in builds, it is only the place of the preview in the order.
            // After Modular Avatar, so the clothes also follow the shapes that its own previews change
            InPhase(BuildPhase.Transforming)
                .AfterPlugin(ModularAvatarName)
                .Run("Preview automatic blendshape sync", _ => { })
                .PreviewingWith(new AutomaticSyncPreview());

            InPhase(BuildPhase.Optimizing).WithRequiredExtension(typeof(VirtualControllerContext), sequence =>
                sequence
                .BeforePlugin(ModularAvatarName)
                .Run(DeleteUnreachableStatesPass.Instance)
                .Then
                .Run(ForceNoLoopOneFrameAnimationPass.Instance)
                .Then
                .Run(DeleteUselessBindingsPass.Instance)
                .Then
                .Run(DeduplicateEmptyAnimationsPass.Instance)
                .Then
                .Run(DeleteCombinerBypassStatesPass.Instance)
                .Then
                .Run(ClearEmptyLayersPass.Instance)
                .Then
                .Run(RemoveOwnComponentsPass.Instance)
                );

            // By now VRCFury has added its parameters, but it only compresses them after this phase.
            // The other optimizers go first, because what they remove no longer reads any parameters
            InPhase(BuildPhase.Optimizing)
                .AfterPlugin(ModularAvatarName)
                .AfterPlugin(AvatarOptimizerName)
                .Run(ReduceParametersPass.Instance);
        }
    }
}
