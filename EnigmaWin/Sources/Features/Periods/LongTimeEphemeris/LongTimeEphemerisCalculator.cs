// LongTimeEphemerisCalculator.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Shared.Conversion;

namespace EnigmaWin.Sources.Features.Periods.LongTimeEphemeris;

public static class LongTimeEphemerisCalculator
{
    private static readonly HashSet<Factors> AlwaysExcluded = [Factors.LogTimeScale, Factors.AgePoint];

    /// <summary>Factors that can meaningfully be shown for the given observer position, excluding non-positional factors.</summary>
    public static IReadOnlyList<Factors> AvailableFactors(ObserverPositions observerPosition)
    {
        var positionExcluded = AstronCalcOrchestrator.NotApplicableFactors(observerPosition);

        return FactorsExtensions.StandardOrder.Where(f =>
        {
            if (AlwaysExcluded.Contains(f)) return false;
            if (positionExcluded.Contains(f)) return false;
            var ct = f.CalculationType();
            return ct is not (CalculationTypes.Mundane or CalculationTypes.Lots
                or CalculationTypes.ZodiacFixed or CalculationTypes.Unknown);
        }).ToList();
    }

    /// <summary>Calculates one row (all selected factors, one coordinate) for a single Julian Day.
    /// Factors without a position for this date are left out.</summary>
    public static Dictionary<Factors, double> CalculateRow(
        double jd, IReadOnlyList<Factors> factors, LongTimeEphemerisCoordinate coordinate,
        CalculationConfig config)
    {
        // Hold the lock per row: the ayanamsha is global in the SE. Between rows other calculations can run.
        using var seLock = SEWrapper.Hold();
        if (config.Ayanamsha != Ayanamshas.Tropical)
            SEWrapper.SetAyanamsha(config.Ayanamsha.SeId());

        var eclFlags = SEFlags.DefineFlags(config, CoordinateSystems.Ecliptical);
        var eqFlags  = SEFlags.DefineFlags(config, CoordinateSystems.Equatorial);

        var values = new Dictionary<Factors, double>();

        foreach (var factor in factors)
        {
            if (!factor.IsCalculable(jd)) continue;

            double lon = 0, lat = 0, ra = 0, dec = 0, dist = 0, speedLon = 0, speedDec = 0;

            switch (factor.CalculationType())
            {
                case CalculationTypes.CommonSe:
                {
                    MainAstronomicalPosition? eclPos;
                    MainAstronomicalPosition? eqPos;
                    try
                    {
                        eclPos = SEWrapper.CalculateFactorPosition(jd, factor.SeId(), eclFlags);
                        eqPos  = SEWrapper.CalculateFactorPosition(jd, factor.SeId(), eqFlags);
                    }
                    catch (Exception)
                    {
                        // No ephemeris data available, e.g. a missing file: leave the value out.
                        continue;
                    }
                    if (eclPos is not null)
                    {
                        // The flags already take the ayanamsha into account: do not subtract it again.
                        lon      = eclPos.MainPos;
                        lat      = eclPos.Deviation;
                        dist     = eclPos.Distance;
                        speedLon = eclPos.MainPosSpeed;
                    }
                    if (eqPos is not null)
                    {
                        ra       = eqPos.MainPos;
                        dec      = eqPos.Deviation;
                        speedDec = eqPos.DeviationSpeed;
                    }
                    break;
                }

                default:
                {
                    var calcRequest = new CalcRequest(jd, [factor], (int)HouseSystems.NoHouses.SeId(),
                        0, 0.0, 0.0, 0.0, config);
                    lon  = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(calcRequest, Coordinates.Longitude).Position;
                    lat  = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(calcRequest, Coordinates.Latitude).Position;
                    ra   = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(calcRequest, Coordinates.RightAscension).Position;
                    dec  = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(calcRequest, Coordinates.Declination).Position;
                    dist = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(calcRequest, Coordinates.Distance).Position;

                    var nextCalcRequest = new CalcRequest(jd + 1.0, [factor], (int)HouseSystems.NoHouses.SeId(),
                        0, 0.0, 0.0, 0.0, config);
                    var lonNext = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(nextCalcRequest, Coordinates.Longitude).Position;
                    var decNext = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(nextCalcRequest, Coordinates.Declination).Position;
                    // Smallest difference: the longitude can pass 0 degrees between both moments.
                    speedLon = RangeUtil.ValueToRange(lonNext - lon + 180.0, 0.0, 360.0) - 180.0;
                    speedDec = decNext - dec;
                    break;
                }
            }

            if (lon < 0) lon += 360.0;
            if (lon >= 360.0) lon -= 360.0;

            values[factor] = coordinate switch
            {
                LongTimeEphemerisCoordinate.Longitude        => lon,
                LongTimeEphemerisCoordinate.Latitude          => lat,
                LongTimeEphemerisCoordinate.RightAscension    => ra,
                LongTimeEphemerisCoordinate.Declination        => dec,
                LongTimeEphemerisCoordinate.Distance           => dist,
                LongTimeEphemerisCoordinate.SpeedLongitude     => speedLon,
                LongTimeEphemerisCoordinate.SpeedDeclination   => speedDec,
                _                                                => 0.0
            };
        }

        return values;
    }
}
