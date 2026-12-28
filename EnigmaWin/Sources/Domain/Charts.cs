// Charts.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Collections.Generic;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;

namespace EnigmaWin.Sources.Domain;

/// <summary>Full chart containing all astronomical positions and house positions.</summary>
/// <param name="Coordinates">Dictionary mapping factors to their full positions</param>
/// <param name="HousePositions">House positions including cusps and angular points</param>
/// <param name="SiderealTime">Sidereal time in degrees</param>
/// <param name="JulianDay">Julian day number</param>
/// <param name="Obliquity">Obliquity of the ecliptic in degrees</param>
/// <param name="OmittedFactors">Factors that SE could not calculate (e.g. date out of ephemeris range)</param>
/// <param name="SkippedFactors">Factors that were requested but have no meaning for the observer position,
/// e.g. Sun, Moon and lunar nodes in a heliocentric chart. They are not calculated. Only filled for heliocentric charts.</param>
/// <param name="CalculationConfig">The settings this chart was calculated with; null for a derived chart.</param>
public record FullChart(
    Dictionary<Factors, FullFactorPosition> Coordinates,
    HousePositions HousePositions,
    double SiderealTime,
    double JulianDay,
    double Obliquity,
    List<Factors>? OmittedFactors = null,
    List<Factors>? SkippedFactors = null,
    CalculationConfig? CalculationConfig = null);

