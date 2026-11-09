// ReferenceChartFixture.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;

namespace EnigmaWintest.TestSupport;

// Contents of Fixtures/ReferenceCharts.json: charts with known positions. The file is shared with the Apple
// project, so enum values are written with their Swift case names ("placidus", "geoCentric", "northNode").
// They are mapped to the C# enums by a case-insensitive name match. The North Node is mean or true
// depending on lunarNodeType in the case's calculation settings.

public sealed record ReferenceChartFile(List<ReferenceChartCase> Cases)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    public static string FilePath => Path.Combine(AppContext.BaseDirectory, "Fixtures", "ReferenceCharts.json");

    public static ReferenceChartFile Load() =>
        JsonSerializer.Deserialize<ReferenceChartFile>(File.ReadAllText(FilePath), Options)
        ?? throw new InvalidDataException("ReferenceCharts.json is empty");

    public static string ToJson<T>(T value) => JsonSerializer.Serialize(value, Options);
}

public sealed record ReferenceChartCase(
    string Id,
    string Description,
    // Where the expected values come from.
    string Source,
    // True when the expected values were checked against an independent source.
    bool Verified,
    // Description of a known bug in the house calculation; the houses are then not compared.
    string? KnownIssue,
    ReferenceChartInput Input,
    ReferenceTolerance? Tolerance,
    // Null for a new case: the test then fails and prints the calculated values to paste into the file.
    ReferenceChartExpected? Expected)
{
    public override string ToString() => Id;
}

public sealed record ReferenceChartInput(
    // Date in UT as yyyy-mm-dd; years before 1 are astronomical (0 = 1 BCE).
    string Date,
    // Time in UT as hh:mm:ss.
    string TimeUT,
    string Calendar,
    double Latitude,
    double Longitude,
    double Height,
    string HouseSystem,
    string Ayanamsha,
    string ObserverPosition,
    string ProjectionType,
    string LunarNodeType,
    List<string> Factors)
{
    public AstronomicalDate AstronomicalDate()
    {
        // A leading "-" belongs to the year, so split from the end.
        var parts = Date.Split('-');
        if (parts.Length < 3) throw new FormatException($"Invalid date '{Date}', expected yyyy-mm-dd");
        var day = int.Parse(parts[^1]);
        var month = int.Parse(parts[^2]);
        var year = int.Parse(string.Join("-", parts[..^2]));
        return new AstronomicalDate(year, month, day, Calendar == "gregorian");
    }

    public AstronomicalTime AstronomicalTime()
    {
        var parts = TimeUT.Split(':').Select(int.Parse).ToArray();
        if (parts.Length != 3) throw new FormatException($"Invalid time '{TimeUT}', expected hh:mm:ss");
        return new AstronomicalTime(parts[0], parts[1], parts[2]);
    }

    public CalculationConfig CalculationConfig() => EnigmaWin.Sources.Features.Config.CalculationConfig.Default with
    {
        HouseSystem      = ReferenceNames.Parse<HouseSystems>(HouseSystem),
        Ayanamsha        = ReferenceNames.Parse<Ayanamshas>(Ayanamsha),
        ObserverPosition = ReferenceNames.Parse<ObserverPositions>(ObserverPosition),
        ProjectionType   = ReferenceNames.Parse<ProjectionTypes>(ProjectionType),
        LunarNodeType    = ReferenceNames.Parse<LunarNodeTypes>(LunarNodeType)
    };

    // Builds the request the same way the app does for a chart entered by the user.
    public CalcRequest CalcRequest()
    {
        var config = CalculationConfig();
        return new CalcRequest(
            SEWrapper.JulianDay(AstronomicalDate(), AstronomicalTime()),
            Factors.Select(f => ReferenceNames.Factor(f, config.LunarNodeType)).ToList(),
            config.HouseSystem.SeId(),
            258,
            Latitude,
            Longitude,
            Height,
            config);
    }
}

/// <summary>Tolerances in degrees (speeds in degrees per day).</summary>
public sealed record ReferenceTolerance(
    double Positions = 1.0 / 3600.0,
    double Houses = 1.0 / 3600.0,
    double Speeds = 1.0e-5);

public sealed record ReferenceChartExpected(
    double JulianDay,
    double Obliquity,
    Dictionary<string, ReferenceFactorPosition> Factors,
    List<string> OmittedFactors,
    // Factors without meaning for the observer position (heliocentric charts); null means not checked.
    List<string>? SkippedFactors,
    ReferenceHouses? Houses)
{
    // The expected values as calculated now; used to record a new case.
    public static ReferenceChartExpected FromChart(FullChart chart, HouseSystems houseSystem)
    {
        var factors = new Dictionary<string, ReferenceFactorPosition>();
        foreach (var (factor, position) in chart.Coordinates)
        {
            if (position.Ecliptical.Length == 0 || position.Equatorial.Length == 0) continue;
            var ecl = position.Ecliptical[0];
            var equ = position.Equatorial[0];
            factors[ReferenceNames.Name(factor)] = new ReferenceFactorPosition(
                ecl.MainPos, ecl.Deviation, ecl.MainPosSpeed, equ.MainPos, equ.Deviation);
        }
        var houses = chart.HousePositions;
        return new ReferenceChartExpected(
            chart.JulianDay,
            chart.Obliquity,
            factors,
            (chart.OmittedFactors ?? []).Select(ReferenceNames.Name).Order(StringComparer.Ordinal).ToList(),
            (chart.SkippedFactors ?? []).Select(ReferenceNames.Name).Order(StringComparer.Ordinal).ToList(),
            houseSystem == HouseSystems.NoHouses
                ? null
                : new ReferenceHouses(houses.Cusps.Select(c => c.Longitude).ToList(),
                                      houses.Ascendant.Longitude, houses.Midheaven.Longitude));
    }
}

public sealed record ReferenceFactorPosition(
    double Longitude,
    double Latitude,
    double LongitudeSpeed,
    double RightAscension,
    double Declination);

public sealed record ReferenceHouses(List<double> Cusps, double Ascendant, double Midheaven);

/// <summary>Conversion between the (Swift) names in the fixture file and the C# enums.</summary>
public static class ReferenceNames
{
    public static T Parse<T>(string name) where T : struct, Enum =>
        Enum.TryParse<T>(name, ignoreCase: true, out var value) && Enum.IsDefined(value)
            ? value
            : throw new ArgumentException($"Unknown {typeof(T).Name} '{name}' in ReferenceCharts.json");

    public static Factors Factor(string name, LunarNodeTypes nodeType) => Parse<Factors>(name);

    public static string Name(Factors factor) =>
        char.ToLowerInvariant(factor.ToString()[0]) + factor.ToString()[1..];
}
