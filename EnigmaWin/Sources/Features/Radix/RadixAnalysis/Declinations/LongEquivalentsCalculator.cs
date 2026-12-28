// LongEquivalentsCalculator.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Shared.Conversion;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.Declinations;

public static class LongEquivalentsCalculator
{
    /// <summary>
    /// Calculates the longitude equivalents for all active factors. The relation between declination and longitude
    /// only holds in the tropical zodiac. For a sidereal chart the longitudes are first converted to tropical,
    /// and the resulting equivalent is converted back to sidereal.
    /// </summary>
    /// <param name="chart">The calculated chart.</param>
    /// <param name="factorConfig">Determines which factors are active.</param>
    /// <param name="siderealOffset">Tropical minus sidereal longitude for the chart; 0.0 for a tropical chart.</param>
    public static List<LongEquivalentResult> Calculate(
        FullChart chart,
        FactorConfig factorConfig,
        double siderealOffset = 0.0)
    {
        var obliquity = chart.Obliquity;
        var sinObl    = Math.Sin(obliquity * Math.PI / 180.0);
        if (sinObl == 0.0) return [];

        var results = new List<LongEquivalentResult>();

        foreach (var setting in factorConfig.Settings)
        {
            if (!setting.IsUsed) continue;

            var lonAndDecl = GetLongitudeAndDeclination(setting.Factor, chart);
            if (lonAndDecl is null) continue;

            var (chartLongitude, rawDecl) = lonAndDecl.Value;
            var longitude = Shifted(chartLongitude, siderealOffset);

            var declination = rawDecl;
            var isOob       = false;
            if (Math.Abs(rawDecl) > obliquity)
            {
                var oobPart = Math.Abs(rawDecl) - obliquity;
                declination = rawDecl > 0.0
                    ? obliquity - oobPart
                    : oobPart - obliquity;
                isOob = true;
            }

            var sinDecl    = Math.Sin(declination * Math.PI / 180.0);
            var candidate1 = Math.Asin(sinDecl / sinObl) * 180.0 / Math.PI;
            if (candidate1 < 0.0) candidate1 += 360.0;

            // The second longitude with the same declination.
            var candidate2 = RangeUtil.ValueToRange(180.0 - candidate1, 0.0, 360.0);

            var equivalent = ShortestDistance(candidate1, longitude) <= ShortestDistance(candidate2, longitude)
                ? candidate1
                : candidate2;

            results.Add(new LongEquivalentResult(setting.Factor, Shifted(equivalent, -siderealOffset), isOob,
                isOob ? declination : null));
        }

        return results;
    }

    /// <summary>Shortest distance between two longitudes, in the range 0–180°.</summary>
    private static double ShortestDistance(double long1, double long2)
    {
        var diff = Math.Abs(long1 - long2);
        return diff > 180.0 ? 360.0 - diff : diff;
    }

    private static double Shifted(double longitude, double offset) =>
        offset == 0.0 ? longitude : RangeUtil.ValueToRange(longitude + offset, 0.0, 360.0);

    private static (double Longitude, double Declination)? GetLongitudeAndDeclination(
        Factors factor, FullChart chart)
    {
        FullCuspPosition? cusp = factor switch
        {
            Factors.Ascendant => chart.HousePositions.Ascendant,
            Factors.Mc        => chart.HousePositions.Midheaven,
            Factors.EastPoint => chart.HousePositions.Eastpoint,
            Factors.Vertex    => chart.HousePositions.Vertex,
            _                 => null
        };

        if (cusp is not null) return (cusp.Longitude, cusp.Declination);

        if (chart.Coordinates.TryGetValue(factor, out var pos)
            && pos.Ecliptical.Length > 0
            && pos.Equatorial.Length > 0)
            return (pos.Ecliptical[0].MainPos, pos.Equatorial[0].Deviation);

        return null;
    }
}
