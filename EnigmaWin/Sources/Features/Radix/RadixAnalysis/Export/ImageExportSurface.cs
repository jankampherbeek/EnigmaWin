// ImageExportSurface.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.Export;

/// <summary>Draws an export as one image.</summary>
public sealed class ImageExportSurface : IExportSurface
{
    private const double PreferredScale = 2.5;
    /// <summary>A long table is drawn with a lower resolution, to limit the size of the image.</summary>
    private const double MaxPixelHeight = 16000;

    private static readonly Typeface TextFace  = new("Segoe UI");
    private static readonly Typeface BoldFace  = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly Typeface GlyphFace = new(
        new FontFamily(new Uri("pack://application:,,,/"), "/Resources/Fonts/#EnigmaAstrology3"),
        FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    private static readonly Brush RowBrush = Frozen(new SolidColorBrush(Color.FromRgb(0xF3, 0xF3, 0xF3)));
    private static readonly Pen LinePen    = Frozen(new Pen(Brushes.Gray, 0.5));

    private readonly DrawingGroup _drawing = new();
    private readonly DrawingContext _context;

    public ImageExportSurface() => _context = _drawing.Open();

    public double PageHeight => double.PositiveInfinity;

    public double MeasureText(string text, double size, ExportTextStyle style)
    {
        var width = 0.0;
        foreach (var run in ExportText.Runs(text)) width += Format(run, size, style).WidthIncludingTrailingWhitespace;
        return width;
    }

    public void DrawText(string text, double size, ExportTextStyle style, double x, double baseline)
    {
        foreach (var run in ExportText.Runs(text))
        {
            var formatted = Format(run, size, style);
            var y         = baseline + (run.IsGlyph ? ExportFonts.GlyphShift(size) : 0) - formatted.Baseline;
            _context.DrawText(formatted, new Point(x, y));
            x += formatted.WidthIncludingTrailingWhitespace;
        }
    }

    public void DrawLine(double x1, double x2, double y) => _context.DrawLine(LinePen, new Point(x1, y), new Point(x2, y));

    public void DrawRowBackground(Rect rect) => _context.DrawRectangle(RowBrush, null, rect);

    public void DrawImage(BitmapSource image, Rect rect) => _context.DrawImage(image, rect);

    public void NewPage() { }

    /// <summary>Finishes the drawing and returns it as a PNG file.</summary>
    public byte[] ToPng(double width, double height)
    {
        _context.Close();
        var scale  = Math.Min(PreferredScale, MaxPixelHeight / height);
        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        using (var context = visual.RenderOpen())
        {
            context.DrawDrawing(_drawing);
        }

        var bitmap = WhiteBitmap(width, height, scale);
        bitmap.Render(visual);
        return Encode(bitmap);
    }

    /// <summary>Bitmap with a white background that also covers the pixels at the edges completely: half transparent
    /// pixels would become a dark line.</summary>
    public static RenderTargetBitmap WhiteBitmap(double width, double height, double scale)
    {
        var background = new DrawingVisual();
        using (var context = background.RenderOpen())
            context.DrawRectangle(Brushes.White, null, new Rect(0, 0, width + 1 / scale, height + 1 / scale));

        var bitmap = new RenderTargetBitmap(
            (int)Math.Ceiling(width * scale), (int)Math.Ceiling(height * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        bitmap.Render(background);
        return bitmap;
    }

    public static byte[] Encode(BitmapSource image)
    {
        using var stream = new MemoryStream();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        encoder.Save(stream);
        return stream.ToArray();
    }

    private static FormattedText Format(ExportTextRun run, double size, ExportTextStyle style) => new(
        run.Text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
        run.IsGlyph ? GlyphFace : style == ExportTextStyle.Bold ? BoldFace : TextFace,
        run.IsGlyph ? ExportFonts.GlyphSize(size) : size,
        style == ExportTextStyle.Subdued ? Brushes.DimGray : Brushes.Black, 1.0);

    private static T Frozen<T>(T freezable) where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }
}
