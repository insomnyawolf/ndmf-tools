using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using VRC.SDK3.Avatars.Components;

namespace Inso.FaceTracking
{
    internal static class VrcftSources
    {
        /// <summary>VRChat's own parameters that tell whether tracking is on.</summary>
        internal const string EyeTrackingSwitch = "UserEyeTracking";
        internal const string FaceTrackingSwitch = "UserFaceTracking";

        // How the names of native keys start
        internal const string EyeKeys = "Eye";
        internal const string EyeLookKeys = "EyeLook";
        internal const string EyeClosedKeys = "EyeClosed";

        // Early OSCmooth versions put their mark behind the name instead of in a folder
        private const string OldProxySuffix = "OSCm_Proxy";
        private const string NegativeSuffix = "Negative";

        // Settings of a template, which can share their names with inputs
        private const string SmoothingMark = "Smooth";
        private const string SensitivityMark = "Sensitivity";

        // The folder of current VRCFT templates
        private const string TemplateFolder = "/v2/";

        // Parameters outside of these folders belong to something else,
        // even with the name of an input
        private static readonly string[] TrackingFolders = { "v2/", "Proxy/", "FT/" };

        // How the names of parameters end that templates use to switch tracking on
        private static readonly string[] TrackingSwitchSuffixes = { "TrackingActive", "EyeDilationEnable", "DirectBlend" };

        private static readonly int[] Bits = { 16, 8, 4, 2, 1 };

        /// <summary>What MatchBinary gives for the parameter that holds the sign.</summary>
        internal const int SignBit = 0;

        private static Dictionary<string, TrackingSource> CachedSources;

        /// <summary>Every tracking input by name.</summary>
        public static Dictionary<string, TrackingSource> All => CachedSources ??= new VrcftSourceTable().Build();

        internal static readonly VRCAvatarDescriptor.FaceTrackingKey[] NativeKeys =
            Enumerable.Range(0, (int)VRCAvatarDescriptor.FaceTrackingKey.Max)
                .Select(index => (VRCAvatarDescriptor.FaceTrackingKey)index)
                .ToArray();

        /// <summary>
        /// A number as native expressions need it, whatever the system's language.
        /// </summary>
        internal static string Number(float number) => number.ToString("0.####", CultureInfo.InvariantCulture);

        internal static string NameWithoutFolders(string parameter) => parameter.Substring(parameter.LastIndexOf('/') + 1);

        /// <summary>
        /// Whether a parameter is in the folder that current VRCFT templates use,
        /// and belongs to tracking.
        /// </summary>
        internal static bool IsTemplateTracking(string parameter) => parameter.Contains(TemplateFolder) && IsTracking(parameter);

        internal static bool IsTracking(string parameter)
        {
            return Match(parameter) != null
                || MatchBinary(parameter, out _, out _)
                || SwitchFor(parameter) != null;
        }

        internal static bool IsSmoothing(string parameter) => Contains(parameter, SmoothingMark);

        /// <summary>
        /// VRChat's built-in version of an old "tracking active" parameter, or null.
        /// </summary>
        internal static string SwitchFor(string parameter)
        {
            return NameWithoutFolders(parameter) switch
            {
                "EyeTrackingActive" or "EyeDilationActive" => EyeTrackingSwitch,
                "LipTrackingActive" or "ExpressionTrackingActive" or "EyebrowTrackingActive" => FaceTrackingSwitch,
                _ => null,
            };
        }

        /// <summary>
        /// Whether a parameter switches tracking on, in VRChat itself or in a template.
        /// </summary>
        internal static bool IsTrackingSwitch(string parameter)
        {
            if (parameter == EyeTrackingSwitch || parameter == FaceTrackingSwitch) return true;
            if (SwitchFor(parameter) != null) return true;

            return TrackingSwitchSuffixes.Any(suffix => parameter.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Tracking input named by a parameter, or null.</summary>
        public static TrackingSource Match(string parameter)
        {
            if (string.IsNullOrEmpty(parameter)) return null;

            if (IsSmoothing(parameter) || Contains(parameter, SensitivityMark)) return null;

            if (parameter.EndsWith(OldProxySuffix, StringComparison.Ordinal))
            {
                parameter = RemoveEnd(parameter, OldProxySuffix.Length);
            }

            if (!IsInTrackingFolder(parameter)) return null;

            return All.TryGetValue(NameWithoutFolders(parameter), out var source) ? source : null;
        }

        private static bool IsInTrackingFolder(string parameter)
        {
            var hasFolder = parameter.Contains("/");

            return !hasFolder || TrackingFolders.Any(folder => Contains(parameter, folder));
        }

        /// <summary>
        /// Splits binary parameters such as JawX4 or JawXNegative. The bit is SignBit for the sign.
        /// </summary>
        public static bool MatchBinary(string parameter, out TrackingSource source, out int bit)
        {
            source = null;
            bit = SignBit;

            if (string.IsNullOrEmpty(parameter)) return false;

            if (parameter.EndsWith(NegativeSuffix, StringComparison.Ordinal))
            {
                source = Match(RemoveEnd(parameter, NegativeSuffix.Length));
                return source != null;
            }

            foreach (var candidate in Bits)
            {
                var suffix = candidate.ToString();

                if (!parameter.EndsWith(suffix, StringComparison.Ordinal)) continue;

                source = Match(RemoveEnd(parameter, suffix.Length));
                bit = candidate;
                return source != null;
            }

            return false;
        }

        private static string RemoveEnd(string text, int length) => text.Substring(0, text.Length - length);

        private static bool Contains(string text, string part) => text.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
