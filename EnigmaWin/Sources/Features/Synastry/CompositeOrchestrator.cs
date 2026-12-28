// CompositeOrchestrator.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Shared.Conversion;

namespace EnigmaWin.Sources.Features.Synastry;

/// <summary>How the composite chart's houses (cusps and angles) are derived.</summary>
public abstract record CompositeHouseMethod
{
    /// <summary>Every cusp/angle is the circular mean of the natal cusps/angles.</summary>
    public sealed record MidpointsOnly : CompositeHouseMethod;

    /// <summary>The composite MC is the circular mean of the natal MCs; ARMC is derived from it
    /// and the houses are (re)computed at the given geographic latitude/longitude.</summary>
    public sealed record ReferenceLocation(double Latitude, double Longitude) : CompositeHouseMethod;
}

/// <summary>
/// Builds a composite chart: every factor sits on the (circular) mean of its natal positions
/// across two or more charts. Two conventions for the houses are supported, see
/// <see cref="CompositeHouseMethod"/>.
/// </summary>
public static class CompositeOrchestrator
{
    /// <param name="ayanamsha">The zodiac of the charts. For a sidereal zodiac the longitudes are converted back
    /// to tropical before deriving right ascension, declination and ARMC.</param>
    public static FullChart Calculate(IReadOnlyList<FullChart> charts, int houseSystem, CompositeHouseMethod method,
        Ayanamshas ayanamsha = Ayanamshas.Tropical)
    {
        if (charts.Count < 2)
            throw new ArgumentException("Composite chart needs at least two charts.", nameof(charts));

        var count = charts.Count;
        var obliquity = charts.Average(c => c.Obliquity);
        var julianDay = charts.Average(c => c.JulianDay);

        // tropical longitude = sidereal longitude + ayanamshaOffset. The ayanamsha changes almost linearly
        // with time, so its value at the mean Julian day equals the mean of the values for the charts.
        var ayanamshaOffset = 0.0;
        if (ayanamsha != Ayanamshas.Tropical)
        {
            using var seLock = SEWrapper.Hold();
            SEWrapper.SetAyanamsha(ayanamsha.SeId());
            ayanamshaOffset = SEWrapper.GetAyanamshaOffset(julianDay);
        }

        var (coordinates, omittedFactors) = CompositeCoordinates(charts, obliquity, count, ayanamshaOffset);
        var housePositions = CompositeHousePositions(charts, obliquity, julianDay, houseSystem, method, ayanamshaOffset);
        var skippedFactors = charts
            .SelectMany(c => c.SkippedFactors ?? [])
            .Distinct()
            .ToList();

        return new FullChart(
            Coordinates: coordinates,
            HousePositions: housePositions,
            SiderealTime: housePositions.Midheaven.RightAscension / 15.0,
            JulianDay: julianDay,
            Obliquity: obliquity,
            OmittedFactors: omittedFactors,
            SkippedFactors: skippedFactors.Count > 0 ? skippedFactors : null);
    }

    private static double Tropical(double longitude, double ayanamshaOffset) =>
        RangeUtil.ValueToRange(longitude + ayanamshaOffset, 0.0, 360.0);

    private static double Zodiacal(double tropicalLongitude, double ayanamshaOffset) =>
        RangeUtil.ValueToRange(tropicalLongitude - ayanamshaOffset, 0.0, 360.0);

    // ── Coordinates (planets, nodes, lots, asteroids, …) ────────────────────────

    private static (Dictionary<Factors, FullFactorPosition> Coordinates, List<Factors> Omitted) CompositeCoordinates(
        IReadOnlyList<FullChart> charts, double obliquity, int count, double ayanamshaOffset)
    {
        var coordinates = new Dictionary<Factors, FullFactorPosition>();
        var omitted = new List<Factors>();
        var seWrapper = new SEWrapper();

        var commonFactors = charts
            .Skip(1)
            .Aggregate(new HashSet<Factors>(charts[0].Coordinates.Keys), (acc, c) => { acc.IntersectWith(c.Coordinates.Keys); return acc; });

        foreach (var factor in commonFactors)
        {
            if (factor.CalculationType() == CalculationTypes.Mundane) continue;
            if (charts.Any(c => c.OmittedFactors?.Contains(factor) == true))
            {
                omitted.Add(factor);
                continue;
            }

            var positions = charts
                .Select(c => c.Coordinates.TryGetValue(factor, out var p) && p.Ecliptical.Length > 0 ? p.Ecliptical[0] : null)
                .Where(p => p is not null)
                .Select(p => p!)
                .ToList();
            if (positions.Count != count) continue;

            var longitude = CircularMeanCalculator.Calculate(positions.Select(p => p.MainPos));
            var latitude  = positions.Average(p => p.Deviation);
            var distance  = positions.Average(p => p.Distance);
            var mainSpeed = positions.Average(p => p.MainPosSpeed);
            var devSpeed  = positions.Average(p => p.DeviationSpeed);
            var distSpeed = positions.Average(p => p.DistanceSpeed);

            var ecliptical = new MainAstronomicalPosition(longitude, latitude, distance, mainSpeed, devSpeed, distSpeed);
            var (ra, dec) = seWrapper.EclipticToEquatorial([Tropical(longitude, ayanamshaOffset), latitude], obliquity);
            var equatorial = new MainAstronomicalPosition(ra, dec, distance);

            coordinates[factor] = new FullFactorPosition(
                Ecliptical: [ecliptical],
                Equatorial: [equatorial],
                Horizontal: [new HorizontalPosition(0.0, 0.0)]);
        }

        return (coordinates, omitted);
    }

    // ── House positions ──────────────────────────────────────────────────────

    private static HousePositions CompositeHousePositions(
        IReadOnlyList<FullChart> charts, double obliquity, double julianDay, int houseSystem, CompositeHouseMethod method,
        double ayanamshaOffset)
    {
        var seWrapper = new SEWrapper();

        // longitude: in the zodiac of the charts (tropical or sidereal).
        FullCuspPosition CuspPosition(double longitude, (double Latitude, double Longitude)? geo)
        {
            var (ra, dec) = seWrapper.EclipticToEquatorial([Tropical(longitude, ayanamshaOffset), 0.0], obliquity);
            if (geo is null)
                return new FullCuspPosition(longitude, ra, dec, new HorizontalPosition(0.0, 0.0));

            var horizontal = seWrapper.AzimuthAndAltitude(julianDay, ra, dec, geo.Value.Latitude, geo.Value.Longitude, 0.0);
            return new FullCuspPosition(longitude, ra, dec, new HorizontalPosition(horizontal[0], horizontal[1]));
        }

        FullCuspPosition MeanCusp(IEnumerable<double> longitudes) =>
            CuspPosition(CircularMeanCalculator.Calculate(longitudes), null);

        HousePositions MidpointsOnlyHousePositions()
        {
            // Charts can differ in cusp count, e.g. Gauquelin (36) and a Porphyry fallback (12).
            var cuspCount = charts.Min(c => c.HousePositions.Cusps.Length);
            var cusps = Enumerable.Range(0, cuspCount)
                .Select(i => MeanCusp(charts.Select(c => c.HousePositions.Cusps[i].Longitude)))
                .ToArray();
            return new HousePositions(
                Cusps:      cusps,
                Ascendant:  MeanCusp(charts.Select(c => c.HousePositions.Ascendant.Longitude)),
                Midheaven:  MeanCusp(charts.Select(c => c.HousePositions.Midheaven.Longitude)),
                Eastpoint:  MeanCusp(charts.Select(c => c.HousePositions.Eastpoint.Longitude)),
                Vertex:     MeanCusp(charts.Select(c => c.HousePositions.Vertex.Longitude)),
                PorphyryFallback: charts.Any(c => c.HousePositions.PorphyryFallback));
        }

        switch (method)
        {
            case CompositeHouseMethod.MidpointsOnly:
                return MidpointsOnlyHousePositions();

            case CompositeHouseMethod.ReferenceLocation refLoc:
            {
                var mcLongitude = CircularMeanCalculator.Calculate(charts.Select(c => c.HousePositions.Midheaven.Longitude));
                var (armc, _) = seWrapper.EclipticToEquatorial([Tropical(mcLongitude, ayanamshaOffset), 0.0], obliquity);
                var geo = (refLoc.Latitude, refLoc.Longitude);

                try
                {
                    var houseResult = seWrapper.CalculateHouseResultArmc(armc, refLoc.Latitude, obliquity, (char)houseSystem);
                    var rawCusps = houseResult.Cusps;
                    var ascmc    = houseResult.Ascmc;
                    if (rawCusps.Length < 13 || ascmc.Length < 5)
                        return MidpointsOnlyHousePositions();

                    // swe_houses_armc returns tropical longitudes; convert them to the zodiac of the charts.
                    FullCuspPosition Position(double tropicalLongitude) =>
                        CuspPosition(Zodiacal(tropicalLongitude, ayanamshaOffset), geo);

                    // Charts calculated with 'No houses' have no cusps; the composite then has no cusps either.
                    var withoutCusps = charts.Any(c => c.HousePositions.Cusps.Length == 0);
                    FullCuspPosition[] cusps = withoutCusps
                        ? []
                        : Enumerable.Range(1, rawCusps.Length - 1).Select(i => Position(rawCusps[i])).ToArray();
                    return new HousePositions(
                        Cusps:      cusps,
                        Ascendant:  Position(ascmc[0]),
                        Midheaven:  Position(ascmc[1]),
                        Eastpoint:  Position(ascmc[4]),
                        Vertex:     Position(ascmc[3]),
                        PorphyryFallback: houseResult.PorphyryFallback);
                }
                catch (Exception)
                {
                    return MidpointsOnlyHousePositions();
                }
            }

            default:
                return MidpointsOnlyHousePositions();
        }
    }
}
