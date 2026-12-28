// SecondaryCuspsCalculator.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Linq;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Shared.Conversion;

namespace EnigmaWin.Sources.Features.Progressive.TransitSecDir;

/// <summary>Progressed house cusps, Ascendant and MC for secondary directions.</summary>
/// <param name="Method">The method used.</param>
/// <param name="Cusps">House cusps, index 0 = cusp 1.</param>
/// <param name="Ascendant">Progressed Ascendant.</param>
/// <param name="Mc">Progressed MC.</param>
public sealed record SecondaryCuspPositions(
    SecondaryCuspMethods Method,
    ProgressivePosition[] Cusps,
    ProgressivePosition Ascendant,
    ProgressivePosition Mc);

/// <summary>
/// Calculates progressed house cusps for secondary directions.
/// <list type="bullet">
/// <item>Naibod: the RAMC of the radix is increased with the Naibod key (<see cref="ProgressiveConstants.Naibod"/>)
/// for each tropical year of age. The cusps are calculated for this RAMC and the geographic latitude of birth.</item>
/// <item>Solar arc: the arc between the radix Sun and the secondary Sun is added to the longitude of the radix MC.
/// The cusps are calculated for the RAMC that corresponds with this MC and the geographic latitude of birth.</item>
/// <item>Quotidian: the cusps are calculated for the secondary moment (Julian day) and the birth location.
/// The cusps move somewhat more than 360 degrees per year.</item>
/// </list>
/// The house system and zodiac (tropical/sidereal) of the calculation configuration are used.
/// </summary>
public static class SecondaryCuspsCalculator
{
    /// <param name="method">The method to use; returns null for None.</param>
    /// <param name="radix">The radix chart.</param>
    /// <param name="geoLatitude">Geographic latitude of birth.</param>
    /// <param name="geoLongitude">Geographic longitude of birth.</param>
    /// <param name="calculationConfig">Calculation configuration of the radix (house system and zodiac).</param>
    /// <param name="natalJd">Julian day of birth (UT).</param>
    /// <param name="eventJd">Julian day of the event (UT).</param>
    public static SecondaryCuspPositions? Calculate(
        SecondaryCuspMethods method,
        FullChart radix,
        double geoLatitude,
        double geoLongitude,
        CalculationConfig calculationConfig,
        double natalJd,
        double eventJd)
    {
        if (method == SecondaryCuspMethods.None) return null;

        var seWrapper   = new SEWrapper();
        var ageInYears  = (eventJd - natalJd) / ProgressiveConstants.TropicalYear;
        var secondaryJd = natalJd + ageInYears;
        var obliquity   = radix.Obliquity;
        var houseSystem = calculationConfig.HouseSystem.SeId();
        var ayanamsha   = calculationConfig.Ayanamsha;

        // Difference tropical - sidereal; 0 for the tropical zodiac.
        var ayanamshaOffset = 0.0;
        if (ayanamsha != Ayanamshas.Tropical)
        {
            using var seLock = SEWrapper.Hold();
            SEWrapper.SetAyanamsha(ayanamsha.SeId());
            ayanamshaOffset = SEWrapper.GetAyanamshaOffset(secondaryJd);
        }

        // All house results are tropical.
        HouseCalculationResult houses;
        switch (method)
        {
            case SecondaryCuspMethods.Naibod:
            {
                var armc = Normalize(radix.HousePositions.Midheaven.RightAscension + ageInYears * ProgressiveConstants.Naibod);
                houses = seWrapper.CalculateHouseResultArmc(armc, geoLatitude, obliquity, houseSystem);
                break;
            }
            case SecondaryCuspMethods.SolarArc:
            {
                var radixSun     = SunLongitude(natalJd, calculationConfig);
                var secondarySun = SunLongitude(secondaryJd, calculationConfig);
                var solarArc     = Normalize(secondarySun - radixSun);
                var mcLongitude  = Normalize(radix.HousePositions.Midheaven.Longitude + solarArc);
                var (armc, _)    = seWrapper.EclipticToEquatorial([Normalize(mcLongitude + ayanamshaOffset), 0.0], obliquity);
                houses = seWrapper.CalculateHouseResultArmc(armc, geoLatitude, obliquity, houseSystem);
                break;
            }
            case SecondaryCuspMethods.Quotidian:
                houses = seWrapper.CalculateHouseResult(secondaryJd, 0, geoLatitude, geoLongitude, houseSystem);
                break;
            default:
                return null;
        }

        ProgressivePosition Position(double tropicalLongitude)
        {
            var (_, declination) = seWrapper.EclipticToEquatorial([tropicalLongitude, 0.0], obliquity);
            return new ProgressivePosition(Normalize(tropicalLongitude - ayanamshaOffset), declination);
        }

        // With house system 'No houses' only the ascendant and MC are progressed: no cusps.
        ProgressivePosition[] cusps = calculationConfig.HouseSystem == HouseSystems.NoHouses
            ? []
            : houses.Cusps.Skip(1).Select(Position).ToArray();
        return new SecondaryCuspPositions(method, cusps, Position(houses.Ascmc[0]), Position(houses.Ascmc[1]));
    }

    /// <summary>Longitude of the Sun in the zodiac of the configuration.</summary>
    private static double SunLongitude(double julianDay, CalculationConfig calculationConfig)
    {
        var result = ProgressiveCalculator.PerformCalculation(
            new ProgressiveCalcRequest(julianDay, ProgressiveMethods.SecDir),
            calculationConfig,
            [Factors.Sun]);
        return result.TryGetValue(Factors.Sun, out var sun) ? sun.Longitude : 0.0;
    }

    private static double Normalize(double value) => RangeUtil.ValueToRange(value, 0.0, 360.0);
}
