using Inso.Core;
using nadena.dev.ndmf;
using nadena.dev.ndmf.localization;

namespace Inso.BlendshapeSync
{
    /// <summary>
    /// Shown in the NDMF report when an automatic blendshape sync has no mesh to copy from.
    /// It doesn't stop the build.
    /// </summary>
    internal sealed class NoSourceMeshWarning : SimpleError
    {
        private readonly string ObjectName;

        public override Localizer Localizer => Translator.Localizer;
        public override string TitleKey => nameof(NoSourceMeshWarning);
        public override ErrorSeverity Severity => ErrorSeverity.NonFatal;

        private NoSourceMeshWarning(AutomaticBlendshapeSync automaticSync)
        {
            ObjectName = automaticSync.gameObject.name;

            // The component is destroyed later, its object stays
            AddReference(ObjectRegistry.GetReference(automaticSync.gameObject));
        }

        public static void Report(AutomaticBlendshapeSync automaticSync)
        {
            ErrorReport.ReportError(new NoSourceMeshWarning(automaticSync));
        }

        // There are no translation files yet, so the texts are written here

        public override string FormatTitle()
        {
            return "Automatic Blendshape Sync: no source mesh";
        }

        public override string FormatDetails()
        {
            return $"'{ObjectName}' did nothing because it found no mesh to copy from.";
        }

        public override string FormatHint()
        {
            return "Check the source meshes, they need the body of this avatar. Or remove the component if you don't need it.";
        }
    }
}
