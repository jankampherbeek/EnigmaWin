// IExportSurface.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Windows;
using System.Windows.Media.Imaging;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.Export;

public enum ExportTextStyle { Normal, Bold, Subdued }

/// <summary>Something an export can be drawn on: one long image or the pages of a PDF. All sizes are in points.</summary>
public interface IExportSurface
{
    /// <summary>Height of a page; infinite if there are no pages.</summary>
    double PageHeight { get; }

    double MeasureText(string text, double size, ExportTextStyle style);

    /// <param name="baseline">Vertical position of the baseline of the text.</param>
    void DrawText(string text, double size, ExportTextStyle style, double x, double baseline);

    void DrawLine(double x1, double x2, double y);

    /// <summary>Light background for a row in a table.</summary>
    void DrawRowBackground(Rect rect);

    void DrawImage(BitmapSource image, Rect rect);

    void NewPage();
}
