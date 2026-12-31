// PresentableVspPosition.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using System;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Shared.Glyphs;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.VSP;

/// <summary>Venus Star Point position ready for display in the UI.</summary>
public sealed class PresentableVspPosition
{
    public int    SequenceId     { get; }
    public string Name           { get; }
    public string PhenomenonText { get; }
    public string DateTimeText   { get; }
    public string LongitudeText  { get; }
    public string SignGlyph      { get; }

    // Raw values used for wheel drawing
    public double         Longitude  { get; }
    public double         Jd         { get; }
    public VenusPhenomena Phenomenon { get; }
    public bool           IsEvenRow  { get; }

    public PresentableVspPosition(VspPosition position, IRosetta rosetta)
    {
        SequenceId  = position.SequenceId;
        Name        = rosetta.GetText(RbFile.RadixVsp, NameKey(position.SequenceId));
        Longitude   = position.Longitude;
        Jd          = position.Jd;
        Phenomenon  = position.Phenomenon;
        IsEvenRow   = position.SequenceId % 2 == 0;

        var dt = SEWrapper.DateFromJulianDay(position.Jd, true);
        DateTimeText   = $"{dt.Date.Year:D4}/{dt.Date.Month:D2}/{dt.Date.Day:D2} " +
                         $"{dt.Time.Hour:D2}:{dt.Time.Minute:D2}:{dt.Time.Second:D2}";
        PhenomenonText = rosetta.GetText(RbFile.RadixVsp,
            position.Phenomenon == VenusPhenomena.InferiorConjunction ? "vsp.phen.inferior" : "vsp.phen.superior");

        var signIdx = (int)(((position.Longitude % 360 + 360) % 360) / 30.0);
        var sign    = (Signs)(signIdx + 1); // Signs enum starts at 1
        SignGlyph   = SignGlyphs.Glyph(sign);

        var inSign = position.Longitude % 30.0;
        var deg    = (int)inSign;
        var minD   = (inSign - deg) * 60.0;
        var min    = (int)minD;
        var sec    = (int)((minD - min) * 60.0);
        LongitudeText = $"{deg}°{min:D2}'{sec:D2}\"";
    }

    private static string NameKey(int id) => id switch
    {
        1 or 5 => "vsp.name.leg",
        2 or 4 => "vsp.name.arm",
        _      => "vsp.name.head"
    };
}
