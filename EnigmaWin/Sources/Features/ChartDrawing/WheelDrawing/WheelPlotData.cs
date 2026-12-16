// WheelPlotData.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Windows.Media;
using EnigmaWin.Sources.Domain;

namespace EnigmaWin.Sources.Features.ChartDrawing.WheelDrawing;

/// <summary>A single aspect line ready to be drawn inside the aspect circle.</summary>
public record WheelAspectItem(
    double Angle1,
    double Angle2,
    Color Color,
    double Exactness,
    Aspects Aspect,
    bool InvolvesAngle = false);  // true when Ascendant or MC is one of the factors (hidden without birth time)

/// <summary>A single planet/factor ready to be drawn on the wheel.</summary>
public record WheelPlotItem(
    Factors Factor,
    string Glyph,
    double EclipticLongitude,
    double MundaneAngle,
    double PlotAngle,
    string PositionText,
    SpeedType SpeedType)
{
    public WheelPlotItem WithPlotAngle(double plotAngle) =>
        this with { PlotAngle = plotAngle };
}

/// <summary>All data needed to draw a complete chart wheel.</summary>
public record WheelPlotData(
    double AscendantLongitude,
    double McLongitude,
    double[] CuspLongitudes,
    WheelPlotItem[] PlanetItems,
    bool HasTime,
    WheelAspectItem[] AspectItems)
{
    /// <summary>Longitudes of the house cusps; without cusps (house system 'No houses') the ascendant and MC.</summary>
    public double[] CuspOrAngleLongitudes =>
        CuspLongitudes.Length == 0 ? [AscendantLongitude, McLongitude] : CuspLongitudes;

    /// <summary>True if entry <paramref name="index"/> of <see cref="CuspOrAngleLongitudes"/> is an angle
    /// (ascendant, IC, descendant or MC).</summary>
    public bool IsAngle(int index) => CuspLongitudes.Length == 0 || index % 3 == 0;

    public static readonly WheelPlotData Empty = new(
        AscendantLongitude: 0,
        McLongitude: 0,
        CuspLongitudes: [],
        PlanetItems: [],
        HasTime: false,
        AspectItems: []);
}
