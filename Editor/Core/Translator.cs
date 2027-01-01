using System.Collections.Generic;
using nadena.dev.ndmf.localization;
using UnityEngine;

namespace Inso.Core
{
    internal static class Translator
    {
        // There are no translation files yet
        public static readonly Localizer Localizer = new("en-us", () => new List<LocalizationAsset>());
    }
}
