using Inso.AvatarCommon;
using nadena.dev.ndmf;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Converts the old face tracking on NDMF's build copy, so the scene is never changed.
    /// </summary>
    internal sealed class ConvertFaceTrackingPass : Pass<ConvertFaceTrackingPass>
    {
        protected override void Execute(BuildContext context)
        {
            var root = context.AvatarRootObject;

            ReportExcludedConverters(root);

            if (!root.TryGetComponent<VRCAvatarDescriptor>(out var avatar)) return;

            var settings = SetupDetection.ActiveConverter(avatar);

            if (settings == null) return;

            if (settings.enabled)
            {
                Convert(avatar, settings);
            }

            Object.DestroyImmediate(settings);
        }

        private static void ReportExcludedConverters(GameObject root)
        {
            foreach (var settings in root.GetComponentsInChildren<FaceTrackingToVRChatNative>(true))
            {
                var parent = AvatarSearch.EditorOnlyParent(settings.transform);

                if (parent == null) continue;

                Debug.LogWarning(FaceTrackingConversion.LogPrefix + ConversionWarnings.LeftOut(settings, parent));
            }
        }

        private static void Convert(VRCAvatarDescriptor avatar, FaceTrackingToVRChatNative settings)
        {
            var result = FaceTrackingConversion.Analyse(avatar, settings);

            // Only drop the old setup once there is a replacement for it
            if (!result.Mappings.Exists(mapping => mapping.IsEnabled))
            {
                Debug.LogError($"{FaceTrackingConversion.LogPrefix}Nothing was converted on '{avatar.name}', so its old setup was kept.\n{result.Report()}");
                return;
            }

            NativeFaceTracking.Create(avatar, result, settings);
            OldSetupRemoval.Apply(result.Removal, avatar);

            Debug.Log(FaceTrackingConversion.LogPrefix + result.Report());
        }
    }
}
