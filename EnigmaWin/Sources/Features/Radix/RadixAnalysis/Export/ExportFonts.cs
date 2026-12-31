// ExportFonts.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.IO;
using PdfSharp.Fonts;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.Export;

/// <summary>Fonts for an export: Segoe UI for text and the font of Enigma for the astrological glyphs.</summary>
public static class ExportFonts
{
    public const string TextFamily  = "Segoe UI";
    public const string GlyphFamily = "EnigmaAstrology3";

    /// <summary>Glyphs are drawn a bit larger than the text around them, and a bit lower to stay centered.</summary>
    public static double GlyphSize(double textSize) => textSize * 1.35;

    public static double GlyphShift(double textSize) => textSize * 0.2;

    /// <summary>Makes the fonts available for PDFs, unless another PDF export did that already. All resolvers in the
    /// application know the same fonts.</summary>
    public static void RegisterForPdf()
    {
        GlobalFontSettings.FontResolver ??= new Resolver();
    }

    private sealed class Resolver : IFontResolver
    {
        private const string CourierFamily = "Courier New";
        private const string BoldFace      = TextFamily + "#Bold";

        private readonly Dictionary<string, byte[]> _fonts = new(StringComparer.OrdinalIgnoreCase)
        {
            [GlyphFamily]   = File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Fonts", "EnigmaAstrology3.ttf")),
            [TextFamily]    = SystemFont("segoeui.ttf"),
            [BoldFace]      = SystemFont("segoeuib.ttf"),
            [CourierFamily] = SystemFont("cour.ttf")
        };

        public byte[] GetFont(string faceName) => _fonts[faceName];

        public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic) =>
            isBold && familyName.Equals(TextFamily, StringComparison.OrdinalIgnoreCase) ? new FontResolverInfo(BoldFace)
            : _fonts.ContainsKey(familyName) ? new FontResolverInfo(familyName)
            : null;

        private static byte[] SystemFont(string fileName) =>
            File.ReadAllBytes(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), fileName));
    }
}
