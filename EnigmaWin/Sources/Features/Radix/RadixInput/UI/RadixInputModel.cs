// RadixInputModel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Linq;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;

namespace EnigmaWin.Sources.Features.Radix.RadixInput.UI;

public sealed class RadixInputModel
{
    public sealed record InputData(
        string ChartName,
        int Year,
        int Month,
        int Day,
        CalendarStyle Calendar,
        YearCount YearCount,
        int Hour,
        int Minute,
        int Second,
        int OffsetHour,
        int OffsetMinute,
        int OffsetSecond,
        UTOffsetDirection OffsetDirection,
        DSTOption Dst,
        int LongitudeDegree,
        int LongitudeMinute,
        int LongitudeSecond,
        LongitudeHemisphere LongitudeDirection,
        int LatitudeDegree,
        int LatitudeMinute,
        int LatitudeSecond,
        LatitudeHemisphere LatitudeDirection);

    public CalcRequest CreateCalcRequest(InputData inputData, FactorConfig factorConfig, CalculationConfig calculationConfig)
    {
        var astronomicalYear = ToAstronomicalYear(inputData.Year, inputData.YearCount);
        var gregorian = inputData.Calendar == CalendarStyle.Gregorian;

        var localDate = new AstronomicalDate(
            Year: astronomicalYear,
            Month: inputData.Month,
            Day: inputData.Day,
            Gregorian: gregorian
        );
        var localTime = new AstronomicalTime(
            hour: inputData.Hour,
            minute: inputData.Minute,
            second: inputData.Second
        );

        var localJulianDay = SEWrapper.JulianDay(localDate, localTime);
        var utJulianDay = ToUtJulianDay(localJulianDay, inputData);

        var factorsToUse = factorConfig.Settings
            .Where(s => s.IsUsed)
            .Select(s => s.Factor)
            .ToList();

        return new CalcRequest(
            julianDay: utJulianDay,
            factorsToUse: factorsToUse,
            houseSystem: calculationConfig.HouseSystem.SeId(),
            seFlags: 258,
            latitude: ToDecimalDegrees(
                inputData.LatitudeDegree,
                inputData.LatitudeMinute,
                inputData.LatitudeSecond,
                inputData.LatitudeDirection == LatitudeHemisphere.South
            ),
            longitude: ToDecimalDegrees(
                inputData.LongitudeDegree,
                inputData.LongitudeMinute,
                inputData.LongitudeSecond,
                inputData.LongitudeDirection == LongitudeHemisphere.West
            ),
            height: 0.0,
            configData: calculationConfig
        );
    }

    public FullChart Calculate(InputData inputData, FactorConfig factorConfig, CalculationConfig calculationConfig)
    {
        var request = CreateCalcRequest(inputData, factorConfig, calculationConfig);
        return AstronCalcOrchestrator.PerformCalculation(request);
    }

    public (FullChart Chart, CalcRequest Request) CalculateWithRequest(InputData inputData, FactorConfig factorConfig, CalculationConfig calculationConfig)
    {
        var request = CreateCalcRequest(inputData, factorConfig, calculationConfig);
        var chart = AstronCalcOrchestrator.PerformCalculation(request);
        return (chart, request);
    }

    private static int ToAstronomicalYear(int year, YearCount yearCount)
    {
        return yearCount switch
        {
            YearCount.Astronomical => year,
            YearCount.CE => year > 0 ? year : throw new ArgumentOutOfRangeException(nameof(year), "CE requires year > 0."),
            YearCount.BCE => year > 0 ? 1 - year : throw new ArgumentOutOfRangeException(nameof(year), "BCE requires year > 0."),
            _ => year
        };
    }

    private static double ToUtJulianDay(double localJulianDay, InputData inputData)
        => localJulianDay - TimeZoneOffsetHours(inputData) / 24.0;

    /// <summary>Offset of the local time from UT in decimal hours, daylight saving time included.</summary>
    internal static double TimeZoneOffsetHours(InputData inputData)
    {
        var offsetSeconds = (inputData.OffsetHour * 3600.0) + (inputData.OffsetMinute * 60.0) + inputData.OffsetSecond;
        var utOffsetSign = inputData.OffsetDirection == UTOffsetDirection.Earlier ? 1.0 : -1.0;
        var dstSeconds = inputData.Dst == DSTOption.DST ? -3600.0 : 0.0;
        return -(utOffsetSign * offsetSeconds + dstSeconds) / 3600.0;
    }

    /// <summary>
    /// The time zone identifier to store: the total offset from UT, daylight saving time included, e.g. "+02:00:00".
    /// </summary>
    internal static string TimeZoneIdentifier(InputData inputData) => FormatOffset(TimeZoneOffsetHours(inputData));

    /// <summary>Formats an offset from UT in decimal hours as "+hh:mm:ss" or "-hh:mm:ss".</summary>
    internal static string FormatOffset(double offsetHours)
    {
        var totalSeconds = (int)Math.Round(offsetHours * 3600.0);
        var sign = totalSeconds < 0 ? "-" : "+";
        var abs = Math.Abs(totalSeconds);
        return $"{sign}{abs / 3600:D2}:{abs % 3600 / 60:D2}:{abs % 60:D2}";
    }

    /// <summary>
    /// The original input to store, as entered: "yyyy-mm-dd hh:mm:ss +hh:mm:ss[ DST] Greg.|Jul.".
    /// The offset is the standard offset; ' DST' is added when daylight saving time applies.
    /// </summary>
    internal static string OriginalInput(InputData d)
    {
        var sign = d.OffsetDirection == UTOffsetDirection.Later ? "+" : "-";
        var offset = $"{sign}{d.OffsetHour:D2}:{d.OffsetMinute:D2}:{d.OffsetSecond:D2}";
        var dst = d.Dst == DSTOption.DST ? " DST" : string.Empty;
        var calendar = d.Calendar == CalendarStyle.Julian ? "Jul." : "Greg.";
        return $"{d.Year:D4}-{d.Month:D2}-{d.Day:D2} {d.Hour:D2}:{d.Minute:D2}:{d.Second:D2} {offset}{dst} {calendar}";
    }

    private static double ToDecimalDegrees(int degrees, int minutes, int seconds, bool negative)
    {
        var absolute = degrees + (minutes / 60.0) + (seconds / 3600.0);
        return negative ? -absolute : absolute;
    }
}
