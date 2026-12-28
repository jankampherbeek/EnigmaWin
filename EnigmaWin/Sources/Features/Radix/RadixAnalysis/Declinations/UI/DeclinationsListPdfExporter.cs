// DeclinationsListPdfExporter.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.IO;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using EnigmaWin.Sources.Features.Shared.UI;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.Declinations.UI;

/// <summary>A column in an exported declinations list.</summary>
public sealed record DeclListColumn(string Header, double Width);

/// <summary>A cell in an exported declinations list: plain text, optionally followed by a glyph.
/// Use an empty text for a glyph-only cell.</summary>
public sealed record DeclListCell(string Text, string Glyph = "")
{
    public static DeclListCell GlyphOnly(string glyph) => new("", glyph);
}

/// <summary>
/// Exports a declinations list (title, chart name, calculation settings, table) as a PDF with real vector text.
/// Used by the longitude equivalents and the declination midpoints views.
/// </summary>
public static class DeclinationsListPdfExporter
{
    private const string GlyphFontFamily       = "EnigmaAstrology3";
    private const string GlyphFontResourcePath = "Resources/Fonts/EnigmaAstrology3.ttf";

    private const double PageWidth  = 595;
    private const double PageHeight = 842;
    private const double MarginPt   = 36;
    private const double TitleSize  = 14;
    private const double NameSize   = 11;
    private const double HeaderSize = 10;
    private const double RowSize    = 10;
    private const double GlyphSize  = 13;
    private const double RowHeight  = 16;

    static DeclinationsListPdfExporter()
    {
        if (GlobalFontSettings.FontResolver is null)
            GlobalFontSettings.FontResolver = new EmbeddedGlyphFontResolver();
    }

    public static void Export(string filePath, string title, ChartCaption caption,
                              IReadOnlyList<DeclListColumn> columns, IReadOnlyList<IReadOnlyList<DeclListCell>> rows)
    {
        var document = new PdfDocument();
        var unicode    = XPdfFontOptions.UnicodeDefault;
        var titleFont  = new XFont("Segoe UI", TitleSize, XFontStyleEx.Bold, unicode);
        var nameFont   = new XFont("Segoe UI", NameSize, XFontStyleEx.Regular, unicode);
        var headerFont = new XFont("Segoe UI", HeaderSize, XFontStyleEx.Bold, unicode);
        var monoFont   = new XFont("Courier New", RowSize, XFontStyleEx.Regular, unicode);
        var glyphFont  = new XFont(GlyphFontFamily, GlyphSize, XFontStyleEx.Regular, unicode);

        var tableWidth = 0.0;
        foreach (var c in columns) tableWidth += c.Width;

        XGraphics gfx = null!;
        double y = 0;
        var pageBottom = PageHeight - MarginPt;

        void NewPage()
        {
            var page = document.AddPage();
            page.Width  = XUnit.FromPoint(PageWidth);
            page.Height = XUnit.FromPoint(PageHeight);
            gfx?.Dispose();
            gfx = XGraphics.FromPdfPage(page);
            y   = MarginPt;
        }

        void DrawHeader()
        {
            var hx = MarginPt;
            foreach (var c in columns)
            {
                gfx.DrawString(c.Header, headerFont, XBrushes.Black, new XPoint(hx, y));
                hx += c.Width;
            }
            y += 6;
            gfx.DrawLine(XPens.Gray, MarginPt, y, MarginPt + tableWidth, y);
            y += RowHeight;
        }

        NewPage();
        gfx.DrawString(title, titleFont, XBrushes.Black, new XPoint(MarginPt, y));
        y += TitleSize + 4;
        if (!string.IsNullOrWhiteSpace(caption.Name))
        {
            gfx.DrawString(caption.Name, nameFont, XBrushes.Gray, new XPoint(MarginPt, y));
            y += NameSize + 4;
        }
        y += PdfConfigLines.Draw(gfx, caption.Config, MarginPt, y, PageWidth - 2 * MarginPt);
        y += 12;
        DrawHeader();

        foreach (var row in rows)
        {
            if (y > pageBottom)
            {
                NewPage();
                DrawHeader();
            }

            var rx = MarginPt;
            for (var i = 0; i < columns.Count && i < row.Count; i++)
            {
                var cell = row[i];
                var cx   = rx;
                if (!string.IsNullOrEmpty(cell.Text))
                {
                    gfx.DrawString(cell.Text, monoFont, XBrushes.Black, new XPoint(cx, y));
                    cx += gfx.MeasureString(cell.Text, monoFont).Width + 2;
                }
                if (!string.IsNullOrEmpty(cell.Glyph))
                    gfx.DrawString(cell.Glyph, glyphFont, XBrushes.Black, new XPoint(cx, y + GlyphSize - RowSize));
                rx += columns[i].Width;
            }
            y += RowHeight;
        }

        gfx.Dispose();
        document.Save(filePath);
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
