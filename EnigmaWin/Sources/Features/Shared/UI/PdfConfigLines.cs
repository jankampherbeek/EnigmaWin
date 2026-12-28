// PdfConfigLines.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using PdfSharp.Drawing;

namespace EnigmaWin.Sources.Features.Shared.UI;

/// <summary>Draws the calculation settings in a small font in a PDF with real text.</summary>
public static class PdfConfigLines
{
    private const double FontSize   = 9;
    private const double LineHeight = 12;

    /// <summary>Draws the settings; a line that is too wide continues on the next line, split between two settings.</summary>
    /// <param name="y">Baseline of the first line.</param>
    /// <returns>The height used; 0 if there is nothing to draw.</returns>
    public static double Draw(XGraphics gfx, string config, double x, double y, double maxWidth)
    {
        if (string.IsNullOrWhiteSpace(config)) return 0;
        var font = new XFont("Segoe UI", FontSize, XFontStyleEx.Regular, XPdfFontOptions.UnicodeDefault);
        var used = 0.0;

        void DrawLine(string text)
        {
            gfx.DrawString(text, font, XBrushes.Gray, new XPoint(x, y + used));
            used += LineHeight;
        }

        foreach (var line in config.Split('\n'))
        {
            var current = string.Empty;
            foreach (var part in line.Split(ChartConfigSummary.Separator))
            {
                var longer = current.Length == 0 ? part : current + ChartConfigSummary.Separator + part;
                if (current.Length > 0 && gfx.MeasureString(longer, font).Width > maxWidth)
                {
                    DrawLine(current);
                    current = part;
                }
                else
                {
                    current = longer;
                }
            }
            DrawLine(current);
        }
        return used;
    }
}
