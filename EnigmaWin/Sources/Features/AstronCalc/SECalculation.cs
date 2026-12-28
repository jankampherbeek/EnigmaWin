// SECalculation.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Shared.Conversion;
using Serilog;

namespace EnigmaWin.Sources.Features.AstronCalc;

public static class SECalculation
{
    /// <summary>
    /// Calculates the positions for all factors in the request.
    /// </summary>
    /// <param name="request">The CalcRequest containing calculation parameters.</param>
    /// <returns>A tuple containing a dictionary of factor positions and the obliquity value.</returns>
    public static (Dictionary<Factors, FullFactorPosition> Coordinates, double Obliquity, List<Factors> OmittedFactors) CalculateFactors(
        CalcRequest request,
        int flagsEcliptical,
        int flagsEquatorial
        )
    {
        var julianDay = request.JulianDay;
        var coordinates = new Dictionary<Factors, FullFactorPosition>();
        var omittedFactors = new List<Factors>();

        foreach (var factor in request.FactorsToUse)
        {
            var factorId = factor.SeId(request.ConfigData.LunarNodeType);

            MainAstronomicalPosition? eclipticalPos = null;
            try
            {
                eclipticalPos = SEWrapper.CalculateFactorPosition(julianDay, factorId, flagsEcliptical);
            }
            catch (Exception) { }

            MainAstronomicalPosition? equatorialPos = null;
            try
            {
                equatorialPos = SEWrapper.CalculateFactorPosition(julianDay, factorId, flagsEquatorial);
            }
            catch (Exception) { }

            // Without a position the factor is left out: a position of 0 degrees would look like a real one
            if (eclipticalPos is null)
            {
                omittedFactors.Add(factor);
                continue;
            }

            var eclipticalArray = new MainAstronomicalPosition[1];
            eclipticalArray[0] = eclipticalPos;

            var equatorialArray = new MainAstronomicalPosition[1];
            var horizontalArray = new HorizontalPosition[1];

            if (equatorialPos != null)
            {
                equatorialArray[0] = equatorialPos;
                var seWrapper = new SEWrapper();
                var horizontalCoords = seWrapper.AzimuthAndAltitude(
                    julianDay,
                    equatorialPos.MainPos,
                    equatorialPos.Deviation,
                    request.Latitude,
                    request.Longitude,
                    0.0
                );
                horizontalArray[0] = new HorizontalPosition(horizontalCoords[0], horizontalCoords[1]);
            }
            else
            {
                equatorialArray[0] = new MainAstronomicalPosition(0.0, 0.0, 0.0);
                horizontalArray[0] = new HorizontalPosition(0.0, 0.0);
            }

            coordinates[factor] = new FullFactorPosition(eclipticalArray, equatorialArray, horizontalArray);
        }

        MainAstronomicalPosition? obliquityPosition = null;
        try
        {
            obliquityPosition = SEWrapper.CalculateFactorPosition(julianDay, -1, flagsEcliptical);
        }
        catch (Exception) { }
        var obliquity = obliquityPosition?.MainPos ?? 0.0;

        return (coordinates, obliquity, omittedFactors);
    }
    
    /// <summary>
    /// Calculates house positions (cusps, ascendant, MC, vertex, and eastpoint).
    /// </summary>
    /// <param name="request">The CalcRequest containing calculation parameters.</param>
    /// <param name="obliquity">The obliquity value needed for coordinate conversions.</param>
    /// <returns>A HousePositions struct with all calculated house data.</returns>
    public static HousePositions CalculateHouses(CalcRequest request, double obliquity)
    {
        var julianDay = request.JulianDay;
        
        // Calculate ecliptical positions of houses
        var cusps = new Dictionary<int, double>();
        var mc = 0.0;
        var ascendant = 0.0;
        var vertex = 0.0;
        var eastpoint = 0.0;
        var porphyryFallback = false;
        // Difference tropical - sidereal for this calculation, used to convert sidereal longitudes back to
        // tropical before calculating equatorial and horizontal positions. Taken from the house calculation
        // itself, because Swiss Ephemeris excludes nutation for sidereal houses.
        var siderealToTropical = 0.0;
        var sidereal = request.ConfigData.Ayanamsha != Ayanamshas.Tropical;

        try
        {
            var seWrapper = new SEWrapper();
            // Convert house system int to char (71 = 'G' for Gauquelin in ASCII)
            var houseSystemChar = (char)request.HouseSystem;
            var tropical = seWrapper.CalculateHouseResult(julianDay, 0, request.Latitude, request.Longitude, houseSystemChar);
            var result = tropical;
            if (sidereal)
            {
                using var seLock = SEWrapper.Hold();
                SEWrapper.SetAyanamsha(request.ConfigData.Ayanamsha.SeId());
                result = seWrapper.CalculateHouseResult(julianDay, SEWrapper.SeFlagSidereal, request.Latitude, request.Longitude, houseSystemChar);
                siderealToTropical = RangeUtil.ValueToRange(tropical.Ascmc[0] - result.Ascmc[0], 0.0, 360.0);
            }
            porphyryFallback = result.PorphyryFallback;

            var houseCusps = result.Cusps;
            var ascmc = result.Ascmc;

            // Cusps array includes index 0, so actual houses start at index 1 (12 cusps, or 36 for Gauquelin;
            // after a Porphyry fallback always 12).
            // With 'No houses' only the ascendant and MC (and vertex/eastpoint) are used: no cusps.
            if (request.ConfigData.HouseSystem != HouseSystems.NoHouses)
            {
                for (var index = 1; index < houseCusps.Length; index++)
                {
                    cusps[index] = houseCusps[index];
                }
            }

            // Extract ascendant, midheaven, vertex, and eastpoint from ascmc array
            if (ascmc.Length > 0) ascendant = ascmc[0];
            if (ascmc.Length > 1) mc = ascmc[1];
            if (ascmc.Length > 3) vertex = ascmc[3];
            if (ascmc.Length > 4) eastpoint = ascmc[4];
        }
        catch (Exception ex)
        {
            // If house calculation fails, use default values (already set above)
            Log.Warning(ex, "House calculation failed");
        }

        // Create FullCuspPosition for all cusps
        var fullCusps = new List<FullCuspPosition>();
        var sortedCuspIndices = cusps.Keys.OrderBy(k => k).ToList();
        foreach (var index in sortedCuspIndices)
        {
            if (cusps.TryGetValue(index, out var longitude))
            {
                fullCusps.Add(CreateFullCuspPosition(longitude));
            }
        }
        
        // Create FullCuspPosition for ascendant, midheaven, vertex, and eastpoint
        var fullAscendant = CreateFullCuspPosition(ascendant);
        var fullMidheaven = CreateFullCuspPosition(mc);
        var fullVertex = CreateFullCuspPosition(vertex);
        var fullEastpoint = CreateFullCuspPosition(eastpoint);
        
        // Create HousePositions struct
        return new HousePositions(
            fullCusps.ToArray(),
            fullAscendant,
            fullMidheaven,
            fullEastpoint,
            fullVertex,
            porphyryFallback
        );

        // Convert longitude of houses to full housepositions
        FullCuspPosition CreateFullCuspPosition(double eclipticLongitude)
        {
            // Latitude for houses is always zero; equatorial coordinates are based on the tropical longitude.
            var tropicalLongitude = RangeUtil.ValueToRange(eclipticLongitude + siderealToTropical, 0.0, 360.0);
            var eclipticCoords = new[] { tropicalLongitude, 0.0 };
            var seWrapper = new SEWrapper();
            var (ra, dec) = seWrapper.EclipticToEquatorial(eclipticCoords, obliquity);
            
            // Calculate horizontal position using equatorial coordinates
            var horizontalCoords = seWrapper.AzimuthAndAltitude(
                julianDay,
                ra,
                dec,
                request.Latitude,
                request.Longitude,
                0.0  // Using sea level for house positions
            );
            
            return new FullCuspPosition(
                eclipticLongitude,
                ra,
                dec,
                new HorizontalPosition(horizontalCoords[0], horizontalCoords[1])
            );
        }
    }
}
