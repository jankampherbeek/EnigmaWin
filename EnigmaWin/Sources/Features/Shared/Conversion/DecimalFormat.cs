// DecimalFormat.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Globalization;

namespace EnigmaWin.Sources.Features.Shared.Conversion;

/// <summary>
/// Formats decimal numbers for display, using the decimal separator that belongs to the language of the user interface:
/// a comma for Dutch and French, a point for English and German.
/// </summary>
/// <remarks>
/// Use this for every decimal number that is shown to the user (screens, PDF's, CSV-exports). Do not use it for
/// file formats with a fixed syntax (AAF, Quick*Chart, Enigma-export) or for logging.
/// The language is set by Rosetta.SetLanguage; the default is English.
/// </remarks>
public static class DecimalFormat
{
    /// <summary>Languages that use a comma as decimal separator.</summary>
    private static readonly HashSet<string> CommaLanguages = ["nl", "fr"];

    /// <summary>Language code of the user interface ('en', 'nl', 'de' or 'fr').</summary>
    public static string Language { get; set; } = "en";

    /// <summary>Decimal separator for the language of the user interface.</summary>
    public static string Separator => SeparatorForLanguage(Language);

    /// <summary>Decimal separator for the given language code ('nl', 'fr' → ','; all others → '.').</summary>
    public static string SeparatorForLanguage(string language)
    {
        var code = language.Length >= 2 ? language[..2].ToLowerInvariant() : language.ToLowerInvariant();
        return CommaLanguages.Contains(code) ? "," : ".";
    }

    /// <summary>Formats a value with a fixed number of decimals, e.g. Fixed(12.3456, 2) → "12.35" or "12,35".</summary>
    public static string Fixed(double value, int decimals) => Fixed(value, decimals, Separator);

    /// <summary>Formats a value with a fixed number of decimals and an explicit separator.</summary>
    public static string Fixed(double value, int decimals, string separator) =>
        Localize(value.ToString($"F{Math.Max(0, decimals)}", CultureInfo.InvariantCulture), separator);

    /// <summary>
    /// Formats a value with at most <paramref name="maxDecimals"/> decimals, removing trailing zeros,
    /// e.g. Trimmed(2.50, 4) → "2.5" or "2,5"; Trimmed(3.0, 4) → "3".
    /// </summary>
    public static string Trimmed(double value, int maxDecimals)
    {
        var text = value.ToString($"F{Math.Max(0, maxDecimals)}", CultureInfo.InvariantCulture);
        if (text.Contains('.')) text = text.TrimEnd('0').TrimEnd('.');
        if (text == "-0") text = "0";
        return Localize(text);
    }

    /// <summary>Formats a value with at most <paramref name="digits"/> significant digits, e.g. 22.5 → "22.5" or "22,5".</summary>
    public static string Significant(double value, int digits) =>
        Localize(value.ToString($"G{Math.Max(1, digits)}", CultureInfo.InvariantCulture));

    /// <summary>Label formatter for numeric chart axes.</summary>
    public static string AxisLabel(double value) => Trimmed(value, 4);

    /// <summary>Replaces the decimal point in a number that was formatted with InvariantCulture by the separator of the UI language.</summary>
    public static string Localize(string invariantNumber) => Localize(invariantNumber, Separator);

    private static string Localize(string invariantNumber, string separator) =>
        separator == "." ? invariantNumber : invariantNumber.Replace(".", separator);

    /// <summary>Parses user input that may use either a point or a comma as decimal separator.</summary>
    public static bool TryParse(string? text, out double value)
    {
        value = 0.0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        return double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }
}
