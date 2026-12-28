// AstronCalcOrchestrator.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Collections.Generic;
using System.Linq;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Config;

namespace EnigmaWin.Sources.Features.AstronCalc;

public static class AstronCalcOrchestrator
{
    /// <summary>
    /// Factors that have no meaningful heliocentric position. When the observer position is heliocentric,
    /// these factors are skipped, so they are not part of the calculated chart.
    /// </summary>
    public static readonly IReadOnlySet<Factors> GeocentricOnlyFactors = new HashSet<Factors>
    {
        Factors.Sun, Factors.Moon,
        Factors.NorthNode, Factors.SouthNode,
        Factors.ApogeeMean, Factors.ApogeeKoch, Factors.ApogeeInterpolated, Factors.ApogeeDuval,
        Factors.PersephoneCarteret, Factors.VulcanusCarteret,
        Factors.Priapus, Factors.PriapusKoch, Factors.PriapusDuval, Factors.PriapusInterpolated,
        Factors.Dragon, Factors.Beast, Factors.BlackSun, Factors.Diamond,
        Factors.EastPoint, Factors.Vertex, Factors.FortunaSect, Factors.FortunaNoSect
    };

    /// <summary>
    /// Factors that only have a meaningful heliocentric position. When the observer position is geocentric
    /// or topocentric, these factors are skipped, so they are not part of the calculated chart.
    /// </summary>
    public static readonly IReadOnlySet<Factors> HeliocentricOnlyFactors = new HashSet<Factors> { Factors.Earth };

    /// <summary>Factors without a meaningful position for the given observer position.</summary>
    public static IReadOnlySet<Factors> NotApplicableFactors(ObserverPositions observerPosition) =>
        observerPosition == ObserverPositions.Heliocentric ? GeocentricOnlyFactors : HeliocentricOnlyFactors;

    /// <summary>
    /// Performs a full chart calculation based on the provided request.
    /// Closely mirrors the Swift AstronCalcOrchestrator by delegating to the
    /// various calculation classes (SECalculation, ElementsCalc, FormulaCalc,
    /// FormulaFullCalc, LotsCalc, ZodiacFixedCalc, ApsidesCalc, ObliqueLongitudeCalc).
    /// </summary>
    /// <param name="request">The CalcRequest containing calculation parameters.</param>
    /// <returns>A FullChart with all calculated positions and house data.</returns>
    public static FullChart PerformCalculation(CalcRequest request)
    {
        // Hold the lock for the whole chart: the topocentric position and ayanamsha are global in the SE.
        using var seLock = SEWrapper.Hold();
        var julianDay = request.JulianDay;

        // Define flags for SE calculations (based on config and coordinate system)
        var seFlagsEcliptical = SEFlags.DefineFlags(request.ConfigData, CoordinateSystems.Ecliptical);
        var seFlagsEquatorial = SEFlags.DefineFlags(request.ConfigData, CoordinateSystems.Equatorial);

        var seWrapper = new SEWrapper();

        // Set topocentric if requested
        if (request.ConfigData.ObserverPosition == ObserverPositions.Topocentric)
        {
            SEWrapper.SetTopocentric(request.Longitude, request.Latitude, request.Height);
        }

        // Calculate obliquity using id -1
        var obliquityPosition = SEWrapper.CalculateFactorPosition(
            julianDay,
            -1,
            2   // use SEFLG_SWIEPH, no speed
        );
        var obliquity = obliquityPosition?.MainPos ?? 0.0;

        // Calculate ayanamsha offset if needed
        var ayanamshaOffset = 0.0;
        if (request.ConfigData.Ayanamsha != Ayanamshas.Tropical)
        {
            SEWrapper.SetAyanamsha(request.ConfigData.Ayanamsha.SeId());
            ayanamshaOffset = SEWrapper.GetAyanamshaOffset(julianDay);
        }

        // Calculate houses first (needed for lots and oblique longitudes)
        var housePositions = SECalculation.CalculateHouses(request, obliquity);

        // Sidereal time from RA of MC (RAMC) as in Swift version
        var siderealTime = housePositions.Midheaven.RightAscension / 15.0;

        // Skip factors that have no meaningful position for the observer position
        var notApplicable = NotApplicableFactors(request.ConfigData.ObserverPosition);
        // Reported to the user for heliocentric charts only: Earth is skipped in every geocentric chart
        // where it is selected, which is expected and needs no message.
        List<Factors> skippedFactors = request.ConfigData.ObserverPosition == ObserverPositions.Heliocentric
            ? request.FactorsToUse.Where(notApplicable.Contains).Distinct().ToList()
            : [];

        // Factors without ephemeris data for this date are left out of the chart and reported as omitted
        // Zero Aries is silently left out of a sidereal chart
        var applicableFactors = request.FactorsToUse.Where(factor =>
            !notApplicable.Contains(factor) && factor.IsMeaningful(request.ConfigData.Ayanamsha)).ToList();
        var omittedFactors = applicableFactors.Where(factor => !factor.IsCalculable(julianDay)).ToList();

        // Group factors by calculation type
        var factorsByType = applicableFactors
            .Where(factor => factor.IsCalculable(julianDay))
            .GroupBy(factor => factor.CalculationType())
            .ToDictionary(g => g.Key, g => g.ToList());

        // Calculate factors for each calculation type
        var allCoordinates = new Dictionary<Factors, FullFactorPosition>();

        // Handle CommonSe factors
        var longitudeSun = -1.0;
        var longitudeMoon = -1.0;

        if (factorsByType.TryGetValue(CalculationTypes.CommonSe, out var commonSeFactors) &&
            commonSeFactors.Count > 0)
        {
            // Create a temporary request with only CommonSe factors
            var commonSeRequest = new CalcRequest(
                request.JulianDay,
                commonSeFactors,
                request.HouseSystem,
                request.SEFlags,
                request.Latitude,
                request.Longitude,
                request.Height,
                request.ConfigData
            );

            var (commonSeCoordinates, _, omittedSe) = SECalculation.CalculateFactors(
                commonSeRequest,
                seFlagsEcliptical,
                seFlagsEquatorial);
            foreach (var kvp in commonSeCoordinates)
            {
                allCoordinates[kvp.Key] = kvp.Value;
            }
            omittedFactors.AddRange(omittedSe);

            if (commonSeCoordinates.TryGetValue(Factors.Sun, out var sunPos) &&
                sunPos.Ecliptical.Length > 0)
            {
                longitudeSun = sunPos.Ecliptical[0].MainPos;
            }

            if (commonSeCoordinates.TryGetValue(Factors.Moon, out var moonPos) &&
                moonPos.Ecliptical.Length > 0)
            {
                longitudeMoon = moonPos.Ecliptical[0].MainPos;
            }
        }

        // Handle CommonElements factors (orbital elements based)
        if (factorsByType.TryGetValue(CalculationTypes.CommonElements, out var commonElementsFactors) &&
            commonElementsFactors.Count > 0)
        {
            var elementsRequest = new CalcRequest(
                request.JulianDay,
                commonElementsFactors,
                request.HouseSystem,
                request.SEFlags,
                request.Latitude,
                request.Longitude,
                request.Height,
                request.ConfigData
            );

            var commonElementsCoordinates = ElementsCalc.CalculateElementsFactors(
                elementsRequest,
                seWrapper,
                ayanamshaOffset
            );

            foreach (var kvp in commonElementsCoordinates)
            {
                allCoordinates[kvp.Key] = kvp.Value;
            }
        }

        // Handle CommonFormulaLongitude factors (formula-based longitude only)
        if (factorsByType.TryGetValue(CalculationTypes.CommonFormulaLongitude, out var commonFormulaLongitudeFactors) &&
            commonFormulaLongitudeFactors.Count > 0)
        {
            var commonFormulaLongitudeRequest = new CalcRequest(
                request.JulianDay,
                commonFormulaLongitudeFactors,
                request.HouseSystem,
                request.SEFlags,
                request.Latitude,
                request.Longitude,
                request.Height,
                request.ConfigData
            );

            var commonFormulaLongitudeCoordinates = FormulaCalc.CalculateFormulaFactors(
                seWrapper,
                commonFormulaLongitudeRequest,
                ayanamshaOffset
            );

            foreach (var kvp in commonFormulaLongitudeCoordinates)
            {
                allCoordinates[kvp.Key] = kvp.Value;
            }
        }

        // Handle CommonFormulaFull factors (formula-based full coordinates)
        if (factorsByType.TryGetValue(CalculationTypes.CommonFormulaFull, out var commonFormulaFullFactors) &&
            commonFormulaFullFactors.Count > 0)
        {
            var formulaFullRequest = new CalcRequest(
                request.JulianDay,
                commonFormulaFullFactors,
                request.HouseSystem,
                request.SEFlags,
                request.Latitude,
                request.Longitude,
                request.Height,
                request.ConfigData
            );

            var commonFormulaFullCoordinates = FormulaFullCalc.CalculateFormulaFullFactors(
                seWrapper,
                formulaFullRequest,
                obliquity,
                ayanamshaOffset
            );

            foreach (var kvp in commonFormulaFullCoordinates)
            {
                allCoordinates[kvp.Key] = kvp.Value;
            }
        }

        // Mundane factors take their positions from the house calculation
        if (factorsByType.TryGetValue(CalculationTypes.Mundane, out var mundaneFactors) &&
            mundaneFactors.Count > 0)
        {
            var mundaneCoordinates = CalculateMundaneFactors(mundaneFactors, housePositions);
            foreach (var kvp in mundaneCoordinates)
            {
                allCoordinates[kvp.Key] = kvp.Value;
            }
        }

        // Handle Lots factors
        if (factorsByType.TryGetValue(CalculationTypes.Lots, out var lotsFactors) &&
            lotsFactors.Count > 0)
        {
            var ascendantLongitude = housePositions.Ascendant.Longitude;
            var sunLongitude = longitudeSun > 0.0
                ? longitudeSun
                : (allCoordinates.TryGetValue(Factors.Sun, out var sunPos) &&
                   sunPos.Ecliptical.Length > 0
                    ? sunPos.Ecliptical[0].MainPos
                    : -1.0);

            var moonLongitude = longitudeMoon > 0.0
                ? longitudeMoon
                : (allCoordinates.TryGetValue(Factors.Moon, out var moonPos) &&
                   moonPos.Ecliptical.Length > 0
                    ? moonPos.Ecliptical[0].MainPos
                    : -1.0);

            var isDayChart = allCoordinates.TryGetValue(Factors.Sun, out var sunFullPos) &&
                             sunFullPos.Horizontal.Length > 0 &&
                             sunFullPos.Horizontal[0].Altitude >= 0.0;

            if (sunLongitude > 0.0 && moonLongitude > 0.0)
            {
                var lotsRequest = new CalcRequest(
                    request.JulianDay,
                    lotsFactors,
                    request.HouseSystem,
                    request.SEFlags,
                    request.Latitude,
                    request.Longitude,
                    request.Height,
                    request.ConfigData
                );

                var lotsCoordinates = LotsCalc.CalculateLotsFactors(
                    seWrapper,
                    lotsRequest,
                    obliquity,
                    ascendantLongitude,
                    sunLongitude,
                    moonLongitude,
                    isDayChart,
                    ayanamshaOffset
                );

                foreach (var kvp in lotsCoordinates)
                {
                    allCoordinates[kvp.Key] = kvp.Value;
                }
            }
        }

        // Handle ZodiacFixed factors
        if (factorsByType.TryGetValue(CalculationTypes.ZodiacFixed, out var zodiacFixedFactors) &&
            zodiacFixedFactors.Count > 0)
        {
            var zodiacRequest = new CalcRequest(
                request.JulianDay,
                zodiacFixedFactors,
                request.HouseSystem,
                request.SEFlags,
                request.Latitude,
                request.Longitude,
                request.Height,
                request.ConfigData
            );

            var zodiacFixedCoordinates = ZodiacFixedCalc.ZodiacFixedFactors(
                zodiacRequest,
                obliquity,
                seWrapper
            );

            foreach (var kvp in zodiacFixedCoordinates)
            {
                allCoordinates[kvp.Key] = kvp.Value;
            }
        }

        // Handle Apsides factors
        if (factorsByType.TryGetValue(CalculationTypes.Apsides, out var apsidesFactors) &&
            apsidesFactors.Count > 0)
        {
            var apsidesRequest = new CalcRequest(
                request.JulianDay,
                apsidesFactors,
                request.HouseSystem,
                request.SEFlags,
                request.Latitude,
                request.Longitude,
                request.Height,
                request.ConfigData
            );

            var apsidesCoordinates = ApsidesCalc.CalculateApsidesFactors(
                apsidesRequest,
                obliquity,
                ayanamshaOffset,
                seFlagsEcliptical & ~SEWrapper.SeFlagSidereal,
                seWrapper
            );

            foreach (var kvp in apsidesCoordinates)
            {
                allCoordinates[kvp.Key] = kvp.Value;
            }
        }

        // Handle Unknown factors (still placeholder)
        if (factorsByType.TryGetValue(CalculationTypes.Unknown, out var unknownFactors) &&
            unknownFactors.Count > 0)
        {
            var unknownCoordinates = CalculateUnknownFactors(unknownFactors, request);
            foreach (var kvp in unknownCoordinates)
            {
                allCoordinates[kvp.Key] = kvp.Value;
            }
        }

        // Optional oblique longitude projection
        if (request.ConfigData.ProjectionType == ProjectionTypes.ObliqueLongitude)
        {
            var armc = housePositions.Midheaven.RightAscension;

            // Build array of NamedEclipticCoordinates from allCoordinates
            var factorCoordinates = new List<NamedEclipticCoordinates>();
            foreach (var (factor, position) in allCoordinates)
            {
                if (position.Ecliptical.Length > 0)
                {
                    var ecl = position.Ecliptical[0];
                    factorCoordinates.Add(new NamedEclipticCoordinates(
                        factor,
                        ecl.MainPos,
                        ecl.Deviation
                    ));
                }
            }

            var obliqueLongitudes = ObliqueLongitudeCalc.ObliqueLongitudeForFactor(
                armc,
                obliquity,
                request.Latitude,
                factorCoordinates.ToArray(),
                ayanamshaOffset
            );

            var obliqueLongitudeMap = obliqueLongitudes.ToDictionary(
                x => x.Factor,
                x => x.ObliqueLongitude
            );

            var updatedCoordinates = new Dictionary<Factors, FullFactorPosition>();
            foreach (var (factor, position) in allCoordinates)
            {
                if (obliqueLongitudeMap.TryGetValue(factor, out var obliqueLongitude) &&
                    position.Ecliptical.Length > 0)
                {
                    var updatedEcliptical = new MainAstronomicalPosition[position.Ecliptical.Length];
                    for (var i = 0; i < position.Ecliptical.Length; i++)
                    {
                        var ecl = position.Ecliptical[i];
                        if (i == 0)
                        {
                            updatedEcliptical[i] = new MainAstronomicalPosition(
                                MainPos: obliqueLongitude,
                                Deviation: ecl.Deviation,
                                Distance: ecl.Distance,
                                MainPosSpeed: ecl.MainPosSpeed,
                                DeviationSpeed: ecl.DeviationSpeed,
                                DistanceSpeed: ecl.DistanceSpeed
                            );
                        }
                        else
                        {
                            updatedEcliptical[i] = ecl;
                        }
                    }

                    var updatedPosition = new FullFactorPosition(
                        Ecliptical: updatedEcliptical,
                        Equatorial: position.Equatorial,
                        Horizontal: position.Horizontal
                    );

                    updatedCoordinates[factor] = updatedPosition;
                }
                else
                {
                    updatedCoordinates[factor] = position;
                }
            }

            allCoordinates = updatedCoordinates;
        }

        return new FullChart(
            allCoordinates,
            housePositions,
            siderealTime,
            julianDay,
            obliquity,
            omittedFactors.Count > 0 ? omittedFactors : null,
            skippedFactors.Count > 0 ? skippedFactors : null,
            request.ConfigData
        );
    }


    /// <summary>
    /// Performs a single-coordinate calculation for the first factor in the request.
    /// Only the coordinate system required for the requested coordinate is used, making
    /// this significantly cheaper than PerformCalculation for bulk/research use.
    /// Horizontal coordinates (azimuth/altitude) are not supported.
    /// Lots and Mundane factors are not supported (they require derived values such as
    /// house positions and Sun/Moon longitudes that presuppose a full chart calculation).
    /// </summary>
    /// <param name="request">The CalcRequest. Only the first entry in FactorsToUse is evaluated.</param>
    /// <param name="coordinate">
    /// The specific coordinate to return. Longitude and Latitude use ecliptical coordinates;
    /// RightAscension and Declination use equatorial coordinates; Distance uses ecliptical coordinates.
    /// </param>
    /// <returns>
    /// A tuple of (JulianDay, Position) where Position is the value for the requested coordinate
    /// in degrees (or AU for Distance). Returns (JulianDay, 0.0) when FactorsToUse is empty,
    /// the date is outside the calculable period of the factor,
    /// the calculation type is unsupported, or the underlying calculation fails.
    /// </returns>
    public static (double JulianDay, double Position) PerformSingleCoordinateCalculation(
        CalcRequest request,
        Coordinates coordinate)
    {
        // Hold the lock for the whole calculation: the topocentric position and ayanamsha are global in the SE.
        using var seLock = SEWrapper.Hold();
        var julianDay = request.JulianDay;

        if (request.FactorsToUse.Count == 0)
            return (julianDay, 0.0);

        var factor = request.FactorsToUse[0];
        if (NotApplicableFactors(request.ConfigData.ObserverPosition).Contains(factor) || !factor.IsCalculable(julianDay)
            || !factor.IsMeaningful(request.ConfigData.Ayanamsha))
            return (julianDay, 0.0);

        var seWrapper = new SEWrapper();

        if (request.ConfigData.ObserverPosition == ObserverPositions.Topocentric)
            SEWrapper.SetTopocentric(request.Longitude, request.Latitude, request.Height);

        var ayanamshaOffset = 0.0;
        if (request.ConfigData.Ayanamsha != Ayanamshas.Tropical)
        {
            SEWrapper.SetAyanamsha(request.ConfigData.Ayanamsha.SeId());
            ayanamshaOffset = SEWrapper.GetAyanamshaOffset(julianDay);
        }

        switch (factor.CalculationType())
        {
            case CalculationTypes.CommonSe:
            {
                var coordSystem = (coordinate == Coordinates.RightAscension || coordinate == Coordinates.Declination)
                    ? CoordinateSystems.Equatorial
                    : CoordinateSystems.Ecliptical;
                var flags = SEFlags.DefineFlags(request.ConfigData, coordSystem);
                var pos = SEWrapper.CalculateFactorPosition(julianDay, factor.SeId(request.ConfigData.LunarNodeType), flags);
                return pos is null
                    ? (julianDay, 0.0)
                    : (julianDay, ExtractCoordinate(coordinate, pos));
            }

            case CalculationTypes.CommonElements:
            {
                var results = ElementsCalc.CalculateElementsFactors(request, seWrapper, ayanamshaOffset);
                results.TryGetValue(factor, out var pos);
                return (julianDay, ExtractCoordinateFromFullPosition(coordinate, pos));
            }

            case CalculationTypes.CommonFormulaLongitude:
            {
                var results = FormulaCalc.CalculateFormulaFactors(seWrapper, request, ayanamshaOffset);
                results.TryGetValue(factor, out var pos);
                return (julianDay, ExtractCoordinateFromFullPosition(coordinate, pos));
            }

            case CalculationTypes.CommonFormulaFull:
            {
                var obliquity = CalculateObliquity(julianDay);
                var results = FormulaFullCalc.CalculateFormulaFullFactors(seWrapper, request, obliquity, ayanamshaOffset);
                results.TryGetValue(factor, out var pos);
                return (julianDay, ExtractCoordinateFromFullPosition(coordinate, pos));
            }

            case CalculationTypes.ZodiacFixed:
            {
                var obliquity = CalculateObliquity(julianDay);
                var results = ZodiacFixedCalc.ZodiacFixedFactors(request, obliquity, seWrapper);
                results.TryGetValue(factor, out var pos);
                return (julianDay, ExtractCoordinateFromFullPosition(coordinate, pos));
            }

            case CalculationTypes.Apsides:
            {
                var obliquity = CalculateObliquity(julianDay);
                var seFlagsEcliptical = SEFlags.DefineFlags(request.ConfigData, CoordinateSystems.Ecliptical);
                var results = ApsidesCalc.CalculateApsidesFactors(request, obliquity, ayanamshaOffset, seFlagsEcliptical & ~SEWrapper.SeFlagSidereal, seWrapper);
                results.TryGetValue(factor, out var pos);
                return (julianDay, ExtractCoordinateFromFullPosition(coordinate, pos));
            }

            case CalculationTypes.Lots:
            case CalculationTypes.Mundane:
            case CalculationTypes.Unknown:
            default:
                return (julianDay, 0.0);
        }
    }

    private static double CalculateObliquity(double julianDay) =>
        SEWrapper.CalculateFactorPosition(julianDay, -1, 2)?.MainPos ?? 0.0;

    private static double ExtractCoordinate(Coordinates coordinate, MainAstronomicalPosition pos) =>
        coordinate switch
        {
            Coordinates.Longitude      => pos.MainPos,
            Coordinates.Latitude       => pos.Deviation,
            Coordinates.RightAscension => pos.MainPos,
            Coordinates.Declination    => pos.Deviation,
            Coordinates.Distance       => pos.Distance,
            _                          => 0.0
        };

    private static double ExtractCoordinateFromFullPosition(Coordinates coordinate, FullFactorPosition? position) =>
        position is null ? 0.0 : coordinate switch
        {
            Coordinates.Longitude      => position.Ecliptical.Length > 0 ? position.Ecliptical[0].MainPos    : 0.0,
            Coordinates.Latitude       => position.Ecliptical.Length > 0 ? position.Ecliptical[0].Deviation  : 0.0,
            Coordinates.RightAscension => position.Equatorial.Length > 0 ? position.Equatorial[0].MainPos    : 0.0,
            Coordinates.Declination    => position.Equatorial.Length > 0 ? position.Equatorial[0].Deviation  : 0.0,
            Coordinates.Distance       => position.Ecliptical.Length > 0 ? position.Ecliptical[0].Distance   : 0.0,
            _                          => 0.0
        };

    /// <summary>
    /// Positions of the mundane factors (Ascendant, MC, East Point, Vertex), taken from the house positions.
    /// </summary>
    private static Dictionary<Factors, FullFactorPosition> CalculateMundaneFactors(
        List<Factors> factors,
        HousePositions housePositions)
    {
        var coordinates = new Dictionary<Factors, FullFactorPosition>();
        foreach (var factor in factors)
        {
            FullCuspPosition? cuspPos = factor switch
            {
                Factors.Ascendant => housePositions.Ascendant,
                Factors.Mc        => housePositions.Midheaven,
                Factors.EastPoint => housePositions.Eastpoint,
                Factors.Vertex    => housePositions.Vertex,
                _                 => null
            };
            if (cuspPos is null) continue;
            coordinates[factor] = new FullFactorPosition(
                [new MainAstronomicalPosition(cuspPos.Longitude, 0.0, 0.0)],
                [new MainAstronomicalPosition(cuspPos.RightAscension, cuspPos.Declination, 0.0)],
                [new HorizontalPosition(cuspPos.Horizontal.Azimuth, cuspPos.Horizontal.Altitude)]
            );
        }
        return coordinates;
    }

    /// <summary>
    /// Placeholder for Unknown calculation.
    /// </summary>
    private static Dictionary<Factors, FullFactorPosition> CalculateUnknownFactors(
        List<Factors> factors,
        CalcRequest request)
    {
        // TODO: Handle Unknown calculation type
        var coordinates = new Dictionary<Factors, FullFactorPosition>();
        foreach (var factor in factors)
        {
            // Placeholder: return zero positions
            var zeroPosition = new FullFactorPosition(
                [new MainAstronomicalPosition(0.0, 0.0, 0.0)],
                [new MainAstronomicalPosition(0.0, 0.0, 0.0)],
                [new HorizontalPosition(0.0, 0.0)]
            );
            coordinates[factor] = zeroPosition;
        }
        return coordinates;
    }
}
