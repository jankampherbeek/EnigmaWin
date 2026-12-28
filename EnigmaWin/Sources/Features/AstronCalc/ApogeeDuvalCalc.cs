// ApogeeDuvalCalc.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Shared.Conversion;

namespace EnigmaWin.Sources.Features.AstronCalc;

/// <summary>
/// Calculate corrected apogee using Duval's formula.
/// </summary>
public class ApogeeDuvalCalc
{
    /// <summary>Half of the interval, in days, for the numerical speed.</summary>
    private const double SpeedInterval = 0.05;

    /// <summary>
    /// Speed in longitude, in degrees per day, of the corrected apogee, derived from the positions just before and after.
    /// </summary>
    /// <param name="julianDay">Julian day for UT.</param>
    /// <param name="seWrapper">SEWrapper instance for calculations.</param>
    public double CalcSpeed(double julianDay, SEWrapper seWrapper)
    {
        var before = CalcApogeeDuval(julianDay - SpeedInterval, seWrapper);
        var after  = CalcApogeeDuval(julianDay + SpeedInterval, seWrapper);
        return RangeUtil.ValueToRange(after - before, -180.0, 180.0) / (2.0 * SpeedInterval);
    }

    /// <summary>
    /// Calculate corrected apogee using Duval's formula.
    /// </summary>
    /// <param name="julianDay">Julian day for UT.</param>
    /// <param name="seWrapper">SEWrapper instance for calculations (not used directly, but kept for API compatibility).</param>
    /// <returns>Longitude in degrees (0-360).</returns>
    public double CalcApogeeDuval(double julianDay, SEWrapper seWrapper)
    {
        const int flagsEcl = 2 + 256;  // use SE + speed
        
        var sunPosition = SEWrapper.CalculateFactorPosition(
            julianDay,
            Factors.Sun.SeId(),
            flagsEcl
        );
        
        if (sunPosition == null)
        {
            return 0.0;
        }
        
        var longSun = sunPosition.MainPos;

        var apogeeMeanPosition = SEWrapper.CalculateFactorPosition(
            julianDay,
            Factors.ApogeeMean.SeId(),
            flagsEcl
        );
        
        if (apogeeMeanPosition == null)
        {
            return 0.0;
        }
        
        var longApogeeMean = apogeeMeanPosition.MainPos;
        var diff = RangeUtil.ValueToRange(longSun - longApogeeMean, -180.0, 180.0);

        // Calculate correction factor
        const double factor1 = 12.37;
        var sin2Diff = Math.Sin(MathExtra.DegToRad(2 * diff));
        var factor2 = Math.Sin(MathExtra.DegToRad(2 * (diff - 11.726 * sin2Diff)));
        var sin6Diff = Math.Sin(MathExtra.DegToRad(6 * diff));
        var factor3 = (8.8 / 60.0) * sin6Diff;
        var corrFactor = factor1 * factor2 + factor3;
        return RangeUtil.ValueToRange(longApogeeMean + corrFactor, 0.0, 360.0);
    }
}
