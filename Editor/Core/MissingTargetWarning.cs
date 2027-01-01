using nadena.dev.ndmf;
using nadena.dev.ndmf.localization;
using UnityEditor;

namespace Inso.Core
{
    /// <summary>
    /// Shown in the NDMF report when a component was skipped because its target doesn't exist.
    /// It doesn't stop the build.
    /// </summary>
    internal sealed class MissingTargetWarning : SimpleError
    {
        private readonly string ComponentName;
        private readonly string ObjectName;
        private readonly string TargetDescription;

        public override Localizer Localizer => Translator.Localizer;
        public override string TitleKey => nameof(MissingTargetWarning);
        public override ErrorSeverity Severity => ErrorSeverity.NonFatal;

        private MissingTargetWarning(BoneReferenceComponent component)
        {
            ComponentName = ObjectNames.NicifyVariableName(component.GetType().Name);
            ObjectName = component.gameObject.name;
            TargetDescription = DescribeTarget(component);

            // The component is destroyed right after this, its object stays
            var objectReference = ObjectRegistry.GetReference(component.gameObject);

            AddReference(objectReference);
        }

        /// <summary>Call it before destroying the component.</summary>
        public static void Report(BoneReferenceComponent component)
        {
            var warning = new MissingTargetWarning(component);

            ErrorReport.ReportError(warning);
        }

        // There are no translation files yet, so the texts are written here

        public override string FormatTitle()
        {
            return $"{ComponentName}: target not found";
        }

        public override string FormatDetails()
        {
            return $"'{ObjectName}' was skipped because {TargetDescription}.";
        }

        public override string FormatHint()
        {
            return "Fix the bone or the path, or remove the component if you don't need it.";
        }

        private static string DescribeTarget(BoneReferenceComponent component)
        {
            if (component.HasBone && component.HasPath)
            {
                return $"'{component.SubPath}' wasn't found inside the bone '{component.BoneReference}'";
            }

            if (component.HasBone)
            {
                return $"the avatar doesn't have the bone '{component.BoneReference}'";
            }

            if (component.HasPath)
            {
                return $"'{component.SubPath}' wasn't found in the avatar";
            }

            return "it has no target selected";
        }
    }
}
