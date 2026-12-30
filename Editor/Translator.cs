using nadena.dev.ndmf.localization;
using System.Collections.Generic;
using UnityEngine;

public static class Translator
{
    // There are no translation files yet
    public static readonly Localizer Localizer = new("en-us", () => new List<LocalizationAsset>());
}
