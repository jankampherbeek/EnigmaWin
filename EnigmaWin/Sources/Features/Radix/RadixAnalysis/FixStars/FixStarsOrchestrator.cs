// FixStarsOrchestrator.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Collections.Generic;
using System.Linq;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.FixStars;

public static class FixStarsOrchestrator
{
    public static IReadOnlyList<StarDefinitions> GetSelection(FixStarSelections selection) =>
        StarDefinitions.AllCases
            .Where(s => selection switch
            {
                FixStarSelections.Ptolemy => s.SelectionMembership.InPtolemy,
                FixStarSelections.Robson  => s.SelectionMembership.InRobson,
                FixStarSelections.Brady   => s.SelectionMembership.InBrady,
                _                         => false
            })
            .ToList();

    /// <summary>Position and magnitude of one fixed star.</summary>
    /// <param name="starName">Astronomical name of the star.</param>
    /// <param name="jdUt">Julian day for UT.</param>
    /// <param name="obsPos">Observer position.</param>
    /// <param name="ayanamsha">The zodiac, Tropical for tropical positions.</param>
    /// <param name="geoLon">Geographic longitude of the chart, only used for a topocentric position.</param>
    /// <param name="geoLat">Geographic latitude of the chart, only used for a topocentric position.</param>
    /// <param name="height">Height above sea level in meters, only used for a topocentric position.</param>
    public static FixStarResult? GetFixStar(string starName, double jdUt, ObserverPositions obsPos, Ayanamshas ayanamsha,
        double geoLon, double geoLat, double height)
    {
        // Hold the lock for the whole star: the ayanamsha and the topocentric position are global in the SE.
        using var seLock = SEWrapper.Hold();
        PrepareWrapper(ayanamsha);
        if (obsPos == ObserverPositions.Topocentric)
            SEWrapper.SetTopocentric(geoLon, geoLat, height);
        int eclFlags = BuildFlags(obsPos, ayanamsha, equatorial: false);
        int eqFlags  = BuildFlags(obsPos, ayanamsha, equatorial: true);
        string seName = "," + starName;

        var eclResult = SEWrapper.CalculateFixStar(jdUt, seName, eclFlags);
        var eqResult  = SEWrapper.CalculateFixStar(jdUt, seName, eqFlags);
        var magnitude = SEWrapper.CalculateFixStarMagnitude(seName);

        if (eclResult is null || eqResult is null || magnitude is null)
            return null;

        return new FixStarResult(
            StarName:    starName.Trim(),
            Magnitude:   magnitude.Value,
            Longitude:   eclResult.MainPos,
            Latitude:    eclResult.Deviation,
            Declination: eqResult.Deviation);
    }

    public static IReadOnlyList<FixStarResult> GetFixStarSet(
        IEnumerable<string> starNames, double jdUt, ObserverPositions obsPos, Ayanamshas ayanamsha,
        double geoLon, double geoLat, double height)
        => starNames
            .Select(n => GetFixStar(n, jdUt, obsPos, ayanamsha, geoLon, geoLat, height))
            .OfType<FixStarResult>()
            .ToList();

    private static void PrepareWrapper(Ayanamshas ayanamsha)
    {
        if (ayanamsha != Ayanamshas.Tropical)
            SEWrapper.SetAyanamsha(ayanamsha.SeId());
    }

    private static int BuildFlags(ObserverPositions obsPos, Ayanamshas ayanamsha, bool equatorial)
    {
        int flags = 2 + 256; // SEFLG_SWIEPH + SEFLG_SPEED
        if (equatorial)
            flags += 2048;   // SEFLG_EQUATORIAL
        if (obsPos == ObserverPositions.Topocentric)
            flags += 32768;  // SEFLG_TOPOCTR
        if (obsPos == ObserverPositions.Heliocentric)
            flags += 8;      // SEFLG_HELCTR
        if (ayanamsha != Ayanamshas.Tropical && !equatorial)
            flags += 65536;  // SEFLG_SIDEREAL
        return flags;
    }
}
