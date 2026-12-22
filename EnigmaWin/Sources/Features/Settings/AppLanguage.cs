// AppLanguage.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace EnigmaWin.Sources.Features.Settings;

/// <summary>
/// Language of the user interface: the language chosen in the Settings window, otherwise the display language
/// of Windows, otherwise English.
/// </summary>
public static class AppLanguage
{
    public const string Fallback = "en";

    /// <summary>Codes of the languages for which texts are available.</summary>
    public static IReadOnlyList<string> Supported { get; } = ["en", "nl", "de", "fr"];

    /// <summary>The language to use for the current display language of Windows.</summary>
    /// <param name="chosen">The chosen language, or null to follow Windows.</param>
    public static string Resolve(string? chosen) =>
        Resolve(chosen, CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);

    /// <summary>The chosen language if it is supported, otherwise the system language, otherwise English.</summary>
    public static string Resolve(string? chosen, string systemLanguage)
    {
        if (chosen is not null && Supported.Contains(chosen)) return chosen;
        return Supported.Contains(systemLanguage) ? systemLanguage : Fallback;
    }
}
