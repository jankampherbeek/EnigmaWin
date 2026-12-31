// AnalysisExportLayout.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EnigmaWin.Sources.Features.Shared.UI;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.Export;

/// <summary>Places the contents of an analysis on a surface: an image or the pages of a PDF.</summary>
public sealed class AnalysisExportLayout
{
    // A4 in points.
    public const double PageWidth  = 595;
    public const double PageHeight = 842;

    private const double Margin       = 36;
    private const double ContentWidth = PageWidth - 2 * Margin;
    private const double TitleSize    = 15;
    private const double NameSize     = 11;
    private const double HeadingSize  = 11;
    private const double SmallSize    = 8.5;
    private const double TableSize    = 9.5;
    private const double ColumnGap    = 14;
    private const double RowPadding   = 2.5;
    private const double SectionGap   = 16;
    /// <summary>A table up to this number of rows is not divided over two pages.</summary>
    private const int MaxRowsKeptTogether = 20;
    /// <summary>Pixels per point for the figures: about 250 dpi.</summary>
    private const double FigureResolution = 3.5;
    /// <summary>Points per device independent pixel.</summary>
    private const double PointsPerDip = 0.75;

    private readonly IExportSurface _surface;
    private double _y = Margin;

    private AnalysisExportLayout(IExportSurface surface) => _surface = surface;

    /// <summary>Draws the document.</summary>
    /// <returns>The height used on the last page, including the margin.</returns>
    public static double Draw(AnalysisExportDocument document, IExportSurface surface)
    {
        var layout = new AnalysisExportLayout(surface);
        layout.DrawTop(document);
        foreach (var section in document.Sections)
        {
            layout._y += SectionGap;
            switch (section)
            {
                case ExportFigure figure: layout.DrawFigure(figure); break;
                case ExportTable table:   layout.DrawTable(table); break;
            }
        }
        return layout._y + Margin;
    }

    private double Remaining => _surface.PageHeight - Margin - _y;

    private double FullPage => _surface.PageHeight - 2 * Margin;

    private static double LineHeight(double size) => size * 1.35;

    private void NewPage()
    {
        _surface.NewPage();
        _y = Margin;
    }

    // ── Title, name and settings ────────────────────────────────────────────

    private void DrawTop(AnalysisExportDocument document)
    {
        DrawLines(document.Title, " ", TitleSize, ExportTextStyle.Bold);
        DrawLines(document.Caption.Name, " ", NameSize, ExportTextStyle.Normal);
        DrawLines(document.Caption.Config, ChartConfigSummary.Separator, SmallSize, ExportTextStyle.Subdued);
        foreach (var detail in document.Details)
            DrawLines(detail, ChartConfigSummary.Separator, SmallSize, ExportTextStyle.Subdued);
    }

    private void DrawLines(string text, string separator, double size, ExportTextStyle style)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        foreach (var line in ExportText.Wrap(text, separator, ContentWidth, t => _surface.MeasureText(t, size, style)))
        {
            _surface.DrawText(line, size, style, Margin, _y + size);
            _y += LineHeight(size);
        }
    }

    private static double HeadingHeight(string heading) => heading.Length == 0 ? 0 : LineHeight(HeadingSize) + 4;

    private void DrawHeading(string heading)
    {
        if (heading.Length == 0) return;
        _surface.DrawText(heading, HeadingSize, ExportTextStyle.Bold, Margin, _y + HeadingSize);
        _y += HeadingHeight(heading);
    }

    // ── Figures ─────────────────────────────────────────────────────────────

    private void DrawFigure(ExportFigure figure)
    {
        var (image, size) = Render(figure);
        if (size.Width <= 0 || size.Height <= 0) return;

        var headingHeight = HeadingHeight(figure.Heading);
        if (headingHeight + size.Height > Remaining && _y > Margin)
            NewPage();
        // Higher than a page: make it smaller.
        var scale = Math.Min(1, (Remaining - headingHeight) / size.Height);

        DrawHeading(figure.Heading);
        _surface.DrawImage(image, new Rect(Margin, _y, size.Width * scale, size.Height * scale));
        _y += size.Height * scale;
    }

    private static (BitmapSource Image, Size Size) Render(ExportFigure figure)
    {
        var element = figure.Create();
        // Black on white, also if the application uses a dark theme.
        var host = new Grid { Background = Brushes.White, Children = { element } };
        TextElement.SetForeground(host, Brushes.Black);
        if (element is Control control) control.Foreground = Brushes.Black;

        host.Measure(new Size(double.IsNaN(figure.Width) ? double.PositiveInfinity : figure.Width,
                              double.IsNaN(figure.Height) ? double.PositiveInfinity : figure.Height));
        var width  = double.IsNaN(figure.Width) ? host.DesiredSize.Width : figure.Width;
        var height = double.IsNaN(figure.Height) ? host.DesiredSize.Height : figure.Height;
        if (width <= 0 || height <= 0) return (new WriteableBitmap(1, 1, 96, 96, PixelFormats.Bgr24, null), new Size());
        host.Arrange(new Rect(0, 0, width, height));
        host.UpdateLayout();

        var displayWidth  = Math.Min(ContentWidth, double.IsNaN(figure.DisplayWidth) ? width * PointsPerDip : figure.DisplayWidth);
        var displayHeight = displayWidth * height / width;
        var scale         = displayWidth * FigureResolution / width;
        var bitmap = ImageExportSurface.WhiteBitmap(width, height, scale);
        bitmap.Render(host);
        return (bitmap, new Size(displayWidth, displayHeight));
    }

    // ── Tables ──────────────────────────────────────────────────────────────

    /// <summary>Lines of text for each cell of a row.</summary>
    private sealed record TableRow(IReadOnlyList<IReadOnlyList<string>> Cells)
    {
        public double Height => Cells.Max(c => c.Count) * LineHeight(TableSize) + 2 * RowPadding;
    }

    private void DrawTable(ExportTable table)
    {
        if (table.Rows.Count == 0 || table.Columns.Count == 0) return;

        var widths = ColumnWidths(table);
        var header = table.HasHeader ? WrapRow(table.Columns.Select(c => c.Header).ToList(), widths, ExportTextStyle.Bold) : null;
        var rows   = table.Rows.Select(r => WrapRow(r, widths, ExportTextStyle.Normal)).ToList();

        var top   = HeadingHeight(table.Heading) + (header?.Height ?? 0);
        var total = top + rows.Sum(r => r.Height);
        var start = rows.Count <= MaxRowsKeptTogether && total <= FullPage ? total : top + rows.Take(3).Sum(r => r.Height);
        if (start > Remaining && _y > Margin) NewPage();

        DrawHeading(table.Heading);
        DrawHeader(header, table, widths);
        for (var i = 0; i < rows.Count; i++)
        {
            if (rows[i].Height > Remaining)
            {
                NewPage();
                DrawHeader(header, table, widths);
            }
            if (i % 2 == 0)
                _surface.DrawRowBackground(new Rect(Margin - 4, _y, TableWidth(widths) + 8, rows[i].Height));
            DrawRow(rows[i], table, widths, ExportTextStyle.Normal);
        }
    }

    private static double TableWidth(double[] widths) => widths.Sum() + ColumnGap * (widths.Length - 1);

    private void DrawHeader(TableRow? header, ExportTable table, double[] widths)
    {
        if (header is null) return;
        DrawRow(header, table, widths, ExportTextStyle.Bold);
        _surface.DrawLine(Margin - 4, Margin + TableWidth(widths) + 4, _y);
    }

    private void DrawRow(TableRow row, ExportTable table, double[] widths, ExportTextStyle style)
    {
        var x = Margin;
        for (var i = 0; i < row.Cells.Count; i++)
        {
            var baseline = _y + RowPadding + TableSize;
            foreach (var line in row.Cells[i])
            {
                var free   = widths[i] - _surface.MeasureText(line, TableSize, style);
                var indent = table.Columns[i].Align switch
                {
                    ExportAlign.Right  => free,
                    ExportAlign.Center => free / 2,
                    _                  => 0
                };
                _surface.DrawText(line, TableSize, style, x + Math.Max(0, indent), baseline);
                baseline += LineHeight(TableSize);
            }
            x += widths[i] + ColumnGap;
        }
        _y += row.Height;
    }

    private TableRow WrapRow(IReadOnlyList<string> cells, double[] widths, ExportTextStyle style) =>
        new(cells.Select((text, i) =>
            // Some room for rounding differences.
            ExportText.Wrap(text, " ", widths[i] + 0.1, t => _surface.MeasureText(t, TableSize, style))).ToList());

    /// <summary>Widths that fit the contents. If the table becomes too wide, first the headers and then the widest columns
    /// continue on a next line.</summary>
    private double[] ColumnWidths(ExportTable table)
    {
        double Text(string text, ExportTextStyle style) => _surface.MeasureText(text, TableSize, style);

        var available = ContentWidth - ColumnGap * (table.Columns.Count - 1);
        var cells     = table.Columns.Select((_, i) => table.Rows.Max(r => Text(r[i], ExportTextStyle.Normal))).ToArray();
        var widths    = table.Columns.Select((c, i) => Math.Max(cells[i], Text(c.Header, ExportTextStyle.Bold))).ToArray();
        if (widths.Sum() <= available) return widths;

        widths = table.Columns.Select((c, i) =>
            Math.Max(cells[i], c.Header.Split(' ').Max(word => Text(word, ExportTextStyle.Bold)))).ToArray();
        return LimitWidest(widths, available);
    }

    /// <summary>Makes the widest columns equally wide, as far as needed for the available width.</summary>
    public static double[] LimitWidest(double[] widths, double available)
    {
        if (widths.Sum() <= available) return widths;
        var ascending = widths.OrderBy(w => w).ToArray();
        var rest      = available;
        for (var i = 0; i < ascending.Length; i++)
        {
            var share = rest / (ascending.Length - i);
            if (ascending[i] > share) return widths.Select(w => Math.Min(w, share)).ToArray();
            rest -= ascending[i];
        }
        return widths;
    }
}
