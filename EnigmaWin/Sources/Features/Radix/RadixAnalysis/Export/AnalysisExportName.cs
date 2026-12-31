// AnalysisExportName.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.IO;
using System.Linq;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.Export;

/// <summary>Default file name for the export of an analysis: the name of the analysis, followed by the name of the
/// part that is exported (such as a tab), if any.</summary>
public static class AnalysisExportName
{
    private static readonly char[] InvalidCharacters = [.. "/\\:*?\"<>|".Union(Path.GetInvalidFileNameChars())];

    /// <param name="analysis">Localized name of the analysis.</param>
    /// <param name="part">Localized name of the exported part; ignored if empty or equal to the name of the analysis.</param>
    /// <returns>The name without file extension.</returns>
    public static string BaseName(string analysis, string part = "")
    {
        var name        = Clean(analysis);
        var cleanedPart = Clean(part);
        return cleanedPart.Length == 0 || cleanedPart.Equals(name, StringComparison.CurrentCultureIgnoreCase)
            ? name
            : $"{name} - {cleanedPart}";
    }

    private static string Clean(string text) =>
        string.Join(" ", text.Split([.. InvalidCharacters, ' '], StringSplitOptions.RemoveEmptyEntries));
}
