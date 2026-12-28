// FormulaFactorPositions.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Collections.Generic;
using System.Linq;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Shared.Conversion;

namespace EnigmaWin.Sources.Features.Progressive;

/// <summary>
/// Geocentric positions and speeds of factors that are not supported by the Swiss Ephemeris but have their own
/// calculation: hypothetical planets, points derived from the lunar orbit, Black Sun and Diamond.
/// The positions are the same as in a chart. Used by Prenatal and the Progressive Calendar.
/// </summary>
public sealed class FormulaFactorPositions
{
    /// <summary>Half of the interval, in days, for the numerical speeds.</summary>
    private const double SpeedInterval = 0.05;

    /// <summary>
    /// The factors that can be selected as moving factors, in the standard order: everything that has its own
    /// geocentric motion. Mundane points, lots and zero Aries have not, and the Earth is heliocentric only.
    /// </summary>
    public static readonly Factors[] SelectableFactors = FactorsExtensions.SelectableFactors
        .Where(f => f.CalculationType() is not (CalculationTypes.Mundane or CalculationTypes.Lots
                        or CalculationTypes.ZodiacFixed or CalculationTypes.Unknown)
                    && !AstronCalcOrchestrator.NotApplicableFactors(ObserverPositions.Geocentric).Contains(f))
        .ToArray();

    /// <summary>True if the factor has its own calculation and must not be requested from the Swiss Ephemeris.</summary>
    public static bool AppliesTo(Factors factor) => factor.CalculationType() != CalculationTypes.CommonSe;

    /// <summary>False if there is a formula for the longitude only: the declination is unknown, so the factor
    /// cannot take part in parallels and declination events.</summary>
    public static bool HasDeclination(Factors factor) => factor is not
        (Factors.PersephoneCarteret or Factors.VulcanusCarteret or Factors.ApogeeDuval or Factors.PriapusDuval);

    /// <summary>False for the mean apsides (Black Sun, Diamond): these are hardly faster than the nutation, which
    /// would result in meaningless stations.</summary>
    public static bool HasStations(Factors factor) => factor.CalculationType() != CalculationTypes.Apsides;

    private readonly CalculationConfig _zodiacConfig;
    private readonly CalculationConfig _tropicalConfig;

    public FormulaFactorPositions(LunarNodeTypes lunarNodeType, Ayanamshas ayanamsha = Ayanamshas.Tropical)
    {
        _zodiacConfig = CalculationConfig.Default with
        {
            Ayanamsha        = ayanamsha,
            ObserverPosition = ObserverPositions.Geocentric,
            ProjectionType   = ProjectionTypes.TwoDimensional,
            LunarNodeType    = lunarNodeType
        };
        _tropicalConfig = _zodiacConfig with { Ayanamsha = Ayanamshas.Tropical };
    }

    /// <summary>Longitude in the given zodiac.</summary>
    public double Longitude(Factors factor, double jd) => Position(factor, jd, Coordinates.Longitude, _zodiacConfig);

    /// <summary>Speed in longitude per day, always tropical: the moment of a station does not depend on the zodiac.</summary>
    public double LongitudeSpeed(Factors factor, double jd) => Speed(factor, jd, Coordinates.Longitude);

    public double Declination(Factors factor, double jd) => Position(factor, jd, Coordinates.Declination, _tropicalConfig);

    public double DeclinationSpeed(Factors factor, double jd) => Speed(factor, jd, Coordinates.Declination);

    private double Speed(Factors factor, double jd, Coordinates coordinate)
    {
        var before = Position(factor, jd - SpeedInterval, coordinate, _tropicalConfig);
        var after  = Position(factor, jd + SpeedInterval, coordinate, _tropicalConfig);
        return RangeUtil.ValueToRange(after - before, -180.0, 180.0) / (2.0 * SpeedInterval);
    }

    private static double Position(Factors factor, double jd, Coordinates coordinate, CalculationConfig config)
    {
        var request = new CalcRequest(jd, new List<Factors> { factor }, HouseSystems.Placidus.SeId(), 258, 0.0, 0.0, 0.0, config);
        return AstronCalcOrchestrator.PerformSingleCoordinateCalculation(request, coordinate).Position;
    }
}
