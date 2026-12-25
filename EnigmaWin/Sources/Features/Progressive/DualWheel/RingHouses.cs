// RingHouses.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.ChartDrawing.WheelDrawing;
using EnigmaWin.Sources.Features.Config;

namespace EnigmaWin.Sources.Features.Progressive.DualWheel;

/// <summary>House cusps, Ascendant and MC of the ring chart in a dual wheel, as ecliptic longitudes.</summary>
/// <param name="CuspLongitudes">Longitudes of the cusps (index 0 = cusp 1); empty if there are no houses.</param>
public sealed record RingHouses(double[] CuspLongitudes, double AscendantLongitude, double McLongitude)
{
    public static RingHouses FromChart(FullChart chart) => new(
        Array.ConvertAll(chart.HousePositions.Cusps, c => c.Longitude),
        chart.HousePositions.Ascendant.Longitude,
        chart.HousePositions.Midheaven.Longitude);

    /// <summary>Angles on the wheel, using the same angle convention as the inner (radix) wheel.
    /// Null for dials: these have no houses, and opposite angles coincide on the 90° and 45° dials.</summary>
    public RingHouseAngles? ToAngles(DrawingTypes type, double radixAsc, double[] radixCusps)
    {
        if (WheelProjection.IsDial(type)) return null;
        double Angle(double longitude) => WheelProjection.LongitudeToAngle(type, longitude, radixAsc, radixCusps);
        return new RingHouseAngles(Array.ConvertAll(CuspLongitudes, Angle),
                                   Angle(AscendantLongitude), Angle(McLongitude));
    }
}

/// <summary>Angles in degrees on the wheel for the houses of the ring chart.</summary>
public sealed record RingHouseAngles(double[] Cusps, double Ascendant, double Mc);
