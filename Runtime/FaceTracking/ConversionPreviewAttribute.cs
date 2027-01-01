using System;

namespace Inso.FaceTracking
{
    /// <summary>
    /// Shows what will be converted above the settings, and the preview of the mappings below them.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class ConversionPreviewAttribute : Attribute { }
}
