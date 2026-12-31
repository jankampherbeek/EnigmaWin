// ExportText.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.Export;

/// <summary>Part of a text that uses one font.</summary>
public sealed record ExportTextRun(string Text, bool IsGlyph);

/// <summary>Splits texts for an export: into glyphs and normal text, and into lines.</summary>
public static class ExportText
{
    /// <summary>The astrological glyphs are in the private use area of Unicode.</summary>
    private static bool IsGlyph(char c) => c is >= '\uE000' and <= '\uF8FF';

    public static IReadOnlyList<ExportTextRun> Runs(string text)
    {
        var runs  = new List<ExportTextRun>();
        var start = 0;
        for (var i = 1; i <= text.Length; i++)
        {
            if (i < text.Length && IsGlyph(text[i]) == IsGlyph(text[start])) continue;
            runs.Add(new ExportTextRun(text[start..i], IsGlyph(text[start])));
            start = i;
        }
        return runs;
    }

    /// <summary>Divides a text over lines that fit in the width, and splits it only at the separator. A part that is too
    /// wide by itself gets its own line.</summary>
    /// <param name="measure">Returns the width of a text.</param>
    public static IReadOnlyList<string> Wrap(string text, string separator, double maxWidth, Func<string, double> measure)
    {
        var lines = new List<string>();
        foreach (var paragraph in text.Split('\n'))
        {
            // The usual case: no need to measure all the parts.
            if (measure(paragraph) <= maxWidth)
            {
                lines.Add(paragraph);
                continue;
            }

            var parts   = paragraph.Split(separator);
            var current = parts[0];
            foreach (var part in parts.Skip(1))
            {
                var longer = current + separator + part;
                if (measure(longer) <= maxWidth)
                {
                    current = longer;
                    continue;
                }
                lines.Add(current);
                current = part;
            }
            lines.Add(current);
        }
        return lines;
    }
}
