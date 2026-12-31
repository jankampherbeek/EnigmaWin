// PdfExportSurface.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.Export;

/// <summary>Draws an export on the pages of a PDF, with real text; only the figures are images.</summary>
public sealed class PdfExportSurface : IExportSurface, IDisposable
{
    private static readonly XBrush RowBrush = new XSolidBrush(XColor.FromArgb(0xF3, 0xF3, 0xF3));
    private static readonly XPen LinePen    = new(XColors.Gray, 0.5);

    private readonly PdfDocument _document = new();
    private readonly double _pageWidth;
    private XGraphics _graphics;

    public PdfExportSurface(double pageWidth, double pageHeight, string title)
    {
        ExportFonts.RegisterForPdf();
        _pageWidth = pageWidth;
        PageHeight = pageHeight;
        _document.Info.Title = title;
        _graphics = AddPage();
    }

    public double PageHeight { get; }

    public double MeasureText(string text, double size, ExportTextStyle style)
    {
        var width = 0.0;
        foreach (var run in ExportText.Runs(text)) width += _graphics.MeasureString(run.Text, Font(run, size, style)).Width;
        return width;
    }

    public void DrawText(string text, double size, ExportTextStyle style, double x, double baseline)
    {
        var brush = style == ExportTextStyle.Subdued ? XBrushes.DimGray : XBrushes.Black;
        foreach (var run in ExportText.Runs(text))
        {
            var font = Font(run, size, style);
            var y    = baseline + (run.IsGlyph ? ExportFonts.GlyphShift(size) : 0);
            _graphics.DrawString(run.Text, font, brush, new XPoint(x, y));
            x += _graphics.MeasureString(run.Text, font).Width;
        }
    }

    public void DrawLine(double x1, double x2, double y) => _graphics.DrawLine(LinePen, x1, y, x2, y);

    public void DrawRowBackground(Rect rect) =>
        _graphics.DrawRectangle(RowBrush, rect.X, rect.Y, rect.Width, rect.Height);

    public void DrawImage(BitmapSource image, Rect rect)
    {
        using var stream = new MemoryStream(ImageExportSurface.Encode(new FormatConvertedBitmap(image, PixelFormats.Bgr24, null, 0)));
        using var ximage = XImage.FromStream(stream);
        _graphics.DrawImage(ximage, rect.X, rect.Y, rect.Width, rect.Height);
    }

    public void NewPage()
    {
        _graphics.Dispose();
        _graphics = AddPage();
    }

    /// <summary>Finishes the PDF.</summary>
    public byte[] ToPdf()
    {
        _graphics.Dispose();
        using var stream = new MemoryStream();
        _document.Save(stream, false);
        return stream.ToArray();
    }

    public void Dispose()
    {
        _graphics.Dispose();
        _document.Dispose();
    }

    private XGraphics AddPage()
    {
        var page = _document.AddPage();
        page.Width  = XUnit.FromPoint(_pageWidth);
        page.Height = XUnit.FromPoint(PageHeight);
        return XGraphics.FromPdfPage(page);
    }

    private static XFont Font(ExportTextRun run, double size, ExportTextStyle style) => new(
        run.IsGlyph ? ExportFonts.GlyphFamily : ExportFonts.TextFamily,
        run.IsGlyph ? ExportFonts.GlyphSize(size) : size,
        style == ExportTextStyle.Bold && !run.IsGlyph ? XFontStyleEx.Bold : XFontStyleEx.Regular,
        XPdfFontOptions.UnicodeDefault);
}
