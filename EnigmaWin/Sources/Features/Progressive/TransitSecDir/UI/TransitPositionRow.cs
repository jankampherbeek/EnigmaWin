// TransitPositionRow.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Shared.Conversion;
using EnigmaWin.Sources.Features.Shared.Glyphs;

namespace EnigmaWin.Sources.Features.Progressive.TransitSecDir.UI;

/// <summary>Display row for a single transit position.</summary>
public sealed class TransitPositionRow
{
    public string FactorGlyph   { get; }
    /// <summary>True if FactorGlyph is a glyph; false for a plain label such as a house cusp number.</summary>
    public bool   IsGlyph       { get; }
    public string LongitudeText { get; }
    public string SignGlyph     { get; }
    public string DeclinationText { get; }
    public bool   IsOddRow      { get; }

    public TransitPositionRow(Factors factor, ProgressivePosition position, int index)
        : this(GlyphSelector.GetGlyphForFactor(factor), true, position, index)
    {
    }

    /// <param name="label">Glyph of a factor, or the number of a house cusp.</param>
    /// <param name="isGlyph">True if <paramref name="label"/> is a glyph (shown in the astrological font).</param>
    /// <param name="position">The position.</param>
    /// <param name="index">Row index, used for alternating backgrounds.</param>
    public TransitPositionRow(string label, bool isGlyph, ProgressivePosition position, int index)
    {
        FactorGlyph = label;
        IsGlyph     = isGlyph;
        IsOddRow    = index % 2 != 0;

        var (dms, sign, ok) = PositionInDegreesConversion.DoubleToDmsSign(position.Longitude);
        if (ok && sign.HasValue)
        {
            LongitudeText = dms;
            SignGlyph     = GlyphSelector.GetGlyphForSign(sign.Value);
        }
        else
        {
            LongitudeText = DecimalFormat.Fixed(position.Longitude, 4) + "°";
            SignGlyph     = string.Empty;
        }

        DeclinationText = PositionInDegreesConversion.DoubleToDms(position.Declination);
    }
}
