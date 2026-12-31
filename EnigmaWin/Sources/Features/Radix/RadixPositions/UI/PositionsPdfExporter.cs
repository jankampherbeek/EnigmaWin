// PositionsPdfExporter.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using EnigmaWin.Sources.Features.Shared.UI;

namespace EnigmaWin.Sources.Features.Radix.RadixPositions.UI;

/// <summary>A cell in an exported table: plain text, optionally followed by a glyph.
/// Use an empty text for a glyph-only cell.</summary>
public sealed record PositionsPdfCell(string Text, string Glyph = "");

/// <summary>An exported table. The first column is left-aligned, all other columns are right-aligned.</summary>
/// <param name="Warning">Warning above the table, empty if there is none.</param>
public sealed record PositionsPdfTable(
    IReadOnlyList<(string Header, double Width)> Columns,
    IReadOnlyList<IReadOnlyList<PositionsPdfCell>> Rows,
    string Warning = "");

/// <summary>Exports the tables with the positions of factors and cusps as a PDF with real vector text (A4 landscape).</summary>
public static class PositionsPdfExporter
{
    private const string GlyphFontFamily       = "EnigmaAstrology3";
    private const string GlyphFontResourcePath = "Resources/Fonts/EnigmaAstrology3.ttf";

    private const double PageWidth     = 842;
    private const double PageHeight    = 595;
    private const double MarginPt      = 36;
    private const double RowHeight     = 15;
    private const double HeaderHeight  = 18;
    private const double TableGap      = 18;
    private const double WarningHeight = 16;
    private const double GlyphSlot     = 16;
    private const double CellInset     = 3;

    static PositionsPdfExporter()
    {
        if (GlobalFontSettings.FontResolver is null)
            GlobalFontSettings.FontResolver = new EmbeddedGlyphFontResolver();
    }

    public static void Export(string filePath, string title, ChartCaption caption, IReadOnlyList<PositionsPdfTable> tables)
    {
        using var document = CreateDocument(title, caption, tables);
        document.Save(filePath);
    }

    /// <summary>Builds the PDF without saving it.</summary>
    public static PdfDocument CreateDocument(string title, ChartCaption caption, IReadOnlyList<PositionsPdfTable> tables)
    {
        var document    = new PdfDocument();
        var unicode     = XPdfFontOptions.UnicodeDefault;
        var titleFont   = new XFont("Segoe UI", 14, XFontStyleEx.Bold, unicode);
        var nameFont    = new XFont("Segoe UI", 11, XFontStyleEx.Regular, unicode);
        var warningFont = new XFont("Segoe UI", 9, XFontStyleEx.Regular, unicode);
        var headerFont  = new XFont("Segoe UI", 10, XFontStyleEx.Bold, unicode);
        var bodyFont    = new XFont("Segoe UI", 10, XFontStyleEx.Regular, unicode);
        var glyphFont   = new XFont(GlyphFontFamily, 13, XFontStyleEx.Regular, unicode);
        var rowBrush    = new XSolidBrush(XColor.FromArgb(240, 240, 240));

        const double pageBottom = PageHeight - MarginPt;
        const double fullHeight = PageHeight - 2 * MarginPt;

        XGraphics gfx = null!;
        double top = 0;   // upper side of the next line

        void NewPage()
        {
            var page = document.AddPage();
            page.Width  = XUnit.FromPoint(PageWidth);
            page.Height = XUnit.FromPoint(PageHeight);
            gfx?.Dispose();
            gfx = XGraphics.FromPdfPage(page);
            top = MarginPt;
        }

        // Draws a text in a column: left-aligned in the first column, otherwise ending at 'right'.
        void DrawInColumn(string text, XFont font, int columnIndex, double left, double right, double baseline)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (columnIndex == 0)
                gfx.DrawString(text, font, XBrushes.Black, new XPoint(left, baseline));
            else
                gfx.DrawString(text, font, XBrushes.Black, new XPoint(right, baseline), XStringFormats.BaseLineRight);
        }

        void DrawHeader(PositionsPdfTable table)
        {
            var x = MarginPt;
            for (var i = 0; i < table.Columns.Count; i++)
            {
                var (header, width) = table.Columns[i];
                DrawInColumn(header, headerFont, i, x + CellInset, x + width - CellInset, top + 12);
                x += width;
            }
            top += HeaderHeight;
            gfx.DrawLine(XPens.Gray, MarginPt, top, x, top);
        }

        void DrawRow(PositionsPdfTable table, int rowIndex)
        {
            if (rowIndex % 2 == 1)
                gfx.DrawRectangle(rowBrush, MarginPt, top, table.Columns.Sum(c => c.Width), RowHeight);

            var row = table.Rows[rowIndex];
            var x   = MarginPt;
            for (var i = 0; i < table.Columns.Count && i < row.Count; i++)
            {
                var width = table.Columns[i].Width;
                var right = x + width - CellInset;
                if (!string.IsNullOrEmpty(row[i].Glyph))
                {
                    DrawInColumn(row[i].Glyph, glyphFont, i, x + CellInset, right, top + 13);
                    right -= GlyphSlot;
                }
                DrawInColumn(row[i].Text, bodyFont, i, x + CellInset, right, top + 11);
                x += width;
            }
            top += RowHeight;
        }

        NewPage();
        gfx.DrawString(title, titleFont, XBrushes.Black, new XPoint(MarginPt, top + 12));
        top += 20;
        if (!string.IsNullOrWhiteSpace(caption.Name))
        {
            gfx.DrawString(caption.Name, nameFont, XBrushes.Gray, new XPoint(MarginPt, top + 10));
            top += 15;
        }
        top += PdfConfigLines.Draw(gfx, caption.Config, MarginPt, top + 9, PageWidth - 2 * MarginPt);
        top += 12;

        for (var t = 0; t < tables.Count; t++)
        {
            var table = tables[t];
            if (t > 0)
            {
                top += TableGap;
                // Keep a table on one page if it fits on a page.
                var height = HeaderHeight + table.Rows.Count * RowHeight + (table.Warning.Length > 0 ? WarningHeight : 0);
                if (pageBottom - top < Math.Min(height, fullHeight)) NewPage();
            }
            if (table.Warning.Length > 0)
            {
                gfx.DrawString(table.Warning, warningFont, XBrushes.Black, new XPoint(MarginPt, top + 9));
                top += WarningHeight;
            }
            DrawHeader(table);
            for (var i = 0; i < table.Rows.Count; i++)
            {
                if (top + RowHeight > pageBottom)
                {
                    NewPage();
                    DrawHeader(table);
                }
                DrawRow(table, i);
            }
        }

        gfx.Dispose();
        return document;
    }

    /// <summary>
    /// Resolves the embedded EnigmaAstrology3 glyph font plus the system fonts used in the export
    /// (Segoe UI, Courier New), loaded directly from the Windows Fonts folder.
    /// </summary>
    private sealed class EmbeddedGlyphFontResolver : IFontResolver
    {
        private const string WindowsFontsDir = @"C:\Windows\Fonts";

        private readonly Dictionary<string, byte[]> _fontData = new(StringComparer.OrdinalIgnoreCase)
        {
            [GlyphFontFamily] = LoadGlyphFontBytes(),
            ["Segoe UI"]      = LoadSystemFontBytes("segoeui.ttf"),
            ["Segoe UI#Bold"] = LoadSystemFontBytes("segoeuib.ttf"),
            ["Courier New"]   = LoadSystemFontBytes("cour.ttf"),
        };

        public byte[] GetFont(string faceName) =>
            _fontData.TryGetValue(faceName, out var data)
                ? data
                : throw new InvalidOperationException($"Unknown font face '{faceName}'.");

        public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic)
        {
            if (familyName == GlyphFontFamily)
                return new FontResolverInfo(GlyphFontFamily);
            if (familyName.Equals("Segoe UI", StringComparison.OrdinalIgnoreCase))
                return new FontResolverInfo(isBold ? "Segoe UI#Bold" : "Segoe UI");
            if (familyName.Equals("Courier New", StringComparison.OrdinalIgnoreCase))
                return new FontResolverInfo("Courier New");
            return null;
        }

        private static byte[] LoadGlyphFontBytes()
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, GlyphFontResourcePath);
            if (!File.Exists(path))
                throw new FileNotFoundException($"EnigmaAstrology3.ttf not found at '{path}'.");
            return File.ReadAllBytes(path);
        }

        private static byte[] LoadSystemFontBytes(string fileName)
        {
            var path = Path.Combine(WindowsFontsDir, fileName);
            return File.Exists(path)
                ? File.ReadAllBytes(path)
                : throw new FileNotFoundException($"System font '{fileName}' not found in {WindowsFontsDir}.");
        }
    }
}
