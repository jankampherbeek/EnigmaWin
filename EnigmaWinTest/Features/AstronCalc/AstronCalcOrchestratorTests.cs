// AstronCalcOrchestratorTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;

namespace EnigmaWintest.Features.AstronCalc;

/// <summary>Tests for AstronCalcOrchestrator.PerformSingleCoordinateCalculation.</summary>
[TestFixture]
public class AstronCalcOrchestratorTests
{
    // Julian Day for 2010-01-01 0:00 UT — matches the Apple reference tests
    private const double JulianDay = 2455197.5;
    private const double GeoLat    = 52.21805555555556;
    private const double GeoLon    = 6.895555555555555;
    // The configuration and the request use the same house system: 'R' (82) is the Swiss Ephemeris id of Regiomontanus.
    private static readonly int HouseSystemId = HouseSystems.Regiomontanus.SeId();

    private static CalculationConfig TestConfig => new(
        HouseSystems.Regiomontanus,
        Ayanamshas.Tropical,
        ObserverPositions.Geocentric,
        ProjectionTypes.TwoDimensional,
        LunarNodeTypes.MeanNode,
        LotsTypes.Sect);

    private CalcRequest MakeRequest(List<Factors> factors) => new(
        JulianDay,
        factors,
        HouseSystemId,
        2,          // SEFlags
        GeoLat,
        GeoLon,
        0.0,
        TestConfig);

    [SetUp]
    public void SetUp()
    {
        try
        {
            var ephePath = Environment.GetEnvironmentVariable("EPHE_PATH") ?? Environment.CurrentDirectory;
            SEWrapper.SeInitializer(ephePath);
        }
        catch (Exception)
        {
            // Initialization failure is handled per-test via _seAvailable
        }
    }

    [TearDown]
    public void TearDown()
    {
        try { SEWrapper.CloseEphemeris(); }
        catch (Exception) { /* ignore */ }
    }

    private static bool SeAvailable()
    {
        try { _ = new SEWrapper(); return true; }
        catch (Exception) { return false; }
    }

    // ── CommonSe ─────────────────────────────────────────────────────────────

    [Test]
    public void SingleCoord_CommonSe_Longitude_MatchesKnownValuesForMainPlanets()
    {
        if (!SeAvailable()) Assert.Ignore("Swiss Ephemeris DLL not available.");

        var expectedLongitudes = new Dictionary<Factors, double>
        {
            [Factors.Sun]     = 280.4511630990,
            [Factors.Moon]    = 103.2443853269,
            [Factors.Mercury] = 288.9958888996,
            [Factors.Venus]   = 277.8499668252,
            [Factors.Mars]    = 138.8175005128,
            [Factors.Jupiter] = 326.3588628480,
            [Factors.Saturn]  = 184.5065798899,
            [Factors.Uranus]  = 353.0900907615,
            [Factors.Neptune] = 324.5820935220,
            [Factors.Pluto]   = 273.3088210717
        };

        foreach (var (factor, expected) in expectedLongitudes)
        {
            var request = MakeRequest([factor]);
            var (jd, longitude) = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(
                request, Coordinates.Longitude);

            Assert.That(jd, Is.EqualTo(JulianDay),
                $"Julian day must be preserved for {factor}");
            Assert.That(Math.Abs(longitude - expected), Is.LessThan(1e-3),
                $"Longitude for {factor}: expected {expected}, got {longitude}");
        }
    }

    [Test]
    public void SingleCoord_CommonSe_Latitude_ConsistentWithPerformCalculation()
    {
        if (!SeAvailable()) Assert.Ignore("Swiss Ephemeris DLL not available.");

        var request = MakeRequest([Factors.Sun]);
        var (_, latitude) = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(
            request, Coordinates.Latitude);

        var full = AstronCalcOrchestrator.PerformCalculation(request);
        var expected = full.Coordinates.TryGetValue(Factors.Sun, out var pos) &&
                       pos.Ecliptical.Length > 0
            ? pos.Ecliptical[0].Deviation
            : 0.0;

        Assert.That(Math.Abs(latitude - expected), Is.LessThan(1e-6),
            $"Latitude for Sun: expected {expected}, got {latitude}");
    }

    [Test]
    public void SingleCoord_CommonSe_RightAscension_ConsistentWithPerformCalculation()
    {
        if (!SeAvailable()) Assert.Ignore("Swiss Ephemeris DLL not available.");

        var request = MakeRequest([Factors.Sun]);
        var (_, ra) = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(
            request, Coordinates.RightAscension);

        var full = AstronCalcOrchestrator.PerformCalculation(request);
        var expected = full.Coordinates.TryGetValue(Factors.Sun, out var pos) &&
                       pos.Equatorial.Length > 0
            ? pos.Equatorial[0].MainPos
            : 0.0;

        Assert.That(Math.Abs(ra - expected), Is.LessThan(1e-6),
            $"Right ascension for Sun: expected {expected}, got {ra}");
    }

    [Test]
    public void SingleCoord_CommonSe_Declination_ConsistentWithPerformCalculation()
    {
        if (!SeAvailable()) Assert.Ignore("Swiss Ephemeris DLL not available.");

        var request = MakeRequest([Factors.Sun]);
        var (_, decl) = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(
            request, Coordinates.Declination);

        var full = AstronCalcOrchestrator.PerformCalculation(request);
        var expected = full.Coordinates.TryGetValue(Factors.Sun, out var pos) &&
                       pos.Equatorial.Length > 0
            ? pos.Equatorial[0].Deviation
            : 0.0;

        Assert.That(Math.Abs(decl - expected), Is.LessThan(1e-6),
            $"Declination for Sun: expected {expected}, got {decl}");
    }

    [Test]
    public void SingleCoord_CommonSe_Distance_ConsistentWithPerformCalculation()
    {
        if (!SeAvailable()) Assert.Ignore("Swiss Ephemeris DLL not available.");

        var request = MakeRequest([Factors.Sun]);
        var (_, distance) = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(
            request, Coordinates.Distance);

        var full = AstronCalcOrchestrator.PerformCalculation(request);
        var expected = full.Coordinates.TryGetValue(Factors.Sun, out var pos) &&
                       pos.Ecliptical.Length > 0
            ? pos.Ecliptical[0].Distance
            : 0.0;

        Assert.That(Math.Abs(distance - expected), Is.LessThan(1e-9),
            $"Distance for Sun: expected {expected}, got {distance}");
    }

    // ── CommonElements ────────────────────────────────────────────────────────

    [Test]
    public void SingleCoord_CommonElements_Longitude_ConsistentWithPerformCalculation()
    {
        if (!SeAvailable()) Assert.Ignore("Swiss Ephemeris DLL not available.");

        var request = MakeRequest([Factors.PersephoneRam]);
        var (_, longitude) = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(
            request, Coordinates.Longitude);

        var full = AstronCalcOrchestrator.PerformCalculation(request);
        var expected = full.Coordinates.TryGetValue(Factors.PersephoneRam, out var pos) &&
                       pos.Ecliptical.Length > 0
            ? pos.Ecliptical[0].MainPos
            : 0.0;

        Assert.That(Math.Abs(longitude - expected), Is.LessThan(1e-6),
            $"Longitude for PersephoneRam: expected {expected}, got {longitude}");
    }

    [Test]
    public void SingleCoord_CommonElements_Declination_ConsistentWithPerformCalculation()
    {
        if (!SeAvailable()) Assert.Ignore("Swiss Ephemeris DLL not available.");

        var request = MakeRequest([Factors.PersephoneRam]);
        var (_, decl) = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(
            request, Coordinates.Declination);

        var full = AstronCalcOrchestrator.PerformCalculation(request);
        var expected = full.Coordinates.TryGetValue(Factors.PersephoneRam, out var pos) &&
                       pos.Equatorial.Length > 0
            ? pos.Equatorial[0].Deviation
            : 0.0;

        Assert.That(Math.Abs(decl - expected), Is.LessThan(1e-6),
            $"Declination for PersephoneRam: expected {expected}, got {decl}");
    }

    // ── CommonFormulaLongitude ────────────────────────────────────────────────

    [Test]
    public void SingleCoord_CommonFormulaLongitude_Longitude_ConsistentWithPerformCalculation()
    {
        if (!SeAvailable()) Assert.Ignore("Swiss Ephemeris DLL not available.");

        var request = MakeRequest([Factors.PersephoneCarteret]);
        var (_, longitude) = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(
            request, Coordinates.Longitude);

        var full = AstronCalcOrchestrator.PerformCalculation(request);
        full.Coordinates.TryGetValue(Factors.PersephoneCarteret, out var pos);
        var expected = pos is { Ecliptical.Length: > 0 } ? pos.Ecliptical[0].MainPos : 0.0;

        Assert.That(Math.Abs(longitude - expected), Is.LessThan(1e-6),
            $"Longitude for PersephoneCarteret: expected {expected}, got {longitude}");
    }

    // ── CommonFormulaFull ─────────────────────────────────────────────────────

    [Test]
    public void SingleCoord_CommonFormulaFull_Longitude_ConsistentWithPerformCalculation()
    {
        if (!SeAvailable()) Assert.Ignore("Swiss Ephemeris DLL not available.");

        var request = MakeRequest([Factors.SouthNode]);
        var (_, longitude) = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(
            request, Coordinates.Longitude);

        var full = AstronCalcOrchestrator.PerformCalculation(request);
        var expected = full.Coordinates.TryGetValue(Factors.SouthNode, out var pos) &&
                       pos.Ecliptical.Length > 0
            ? pos.Ecliptical[0].MainPos
            : 0.0;

        Assert.That(Math.Abs(longitude - expected), Is.LessThan(1e-6),
            $"Longitude for SouthNode: expected {expected}, got {longitude}");
    }

    [Test]
    public void SingleCoord_CommonFormulaFull_RightAscension_ConsistentWithPerformCalculation()
    {
        if (!SeAvailable()) Assert.Ignore("Swiss Ephemeris DLL not available.");

        var request = MakeRequest([Factors.SouthNode]);
        var (_, ra) = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(
            request, Coordinates.RightAscension);

        var full = AstronCalcOrchestrator.PerformCalculation(request);
        var expected = full.Coordinates.TryGetValue(Factors.SouthNode, out var pos) &&
                       pos.Equatorial.Length > 0
            ? pos.Equatorial[0].MainPos
            : 0.0;

        Assert.That(Math.Abs(ra - expected), Is.LessThan(1e-6),
            $"Right ascension for SouthNode: expected {expected}, got {ra}");
    }

    // ── ZodiacFixed ───────────────────────────────────────────────────────────

    [Test]
    public void SingleCoord_ZodiacFixed_Longitude_IsZeroForTropicalZodiac()
    {
        if (!SeAvailable()) Assert.Ignore("Swiss Ephemeris DLL not available.");

        var request = MakeRequest([Factors.ZeroAries]);
        var (_, longitude) = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(
            request, Coordinates.Longitude);

        Assert.That(longitude, Is.EqualTo(0.0),
            $"Zero Aries longitude should be 0.0 for tropical zodiac, got {longitude}");
    }

    // ── Apsides ───────────────────────────────────────────────────────────────

    [Test]
    public void SingleCoord_Apsides_Longitude_ConsistentWithPerformCalculation()
    {
        if (!SeAvailable()) Assert.Ignore("Swiss Ephemeris DLL not available.");

        var request = MakeRequest([Factors.BlackSun]);
        var (_, longitude) = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(
            request, Coordinates.Longitude);

        var full = AstronCalcOrchestrator.PerformCalculation(request);
        var expected = full.Coordinates.TryGetValue(Factors.BlackSun, out var pos) &&
                       pos.Ecliptical.Length > 0
            ? pos.Ecliptical[0].MainPos
            : 0.0;

        Assert.That(Math.Abs(longitude - expected), Is.LessThan(1e-6),
            $"Longitude for BlackSun: expected {expected}, got {longitude}");
    }

    // ── Unsupported calculation types ─────────────────────────────────────────

    [Test]
    public void SingleCoord_LotsFactorReturnsZero()
    {
        if (!SeAvailable()) Assert.Ignore("Swiss Ephemeris DLL not available.");

        var request = MakeRequest([Factors.FortunaSect]);
        var (jd, position) = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(
            request, Coordinates.Longitude);

        Assert.That(jd, Is.EqualTo(JulianDay), "Julian day must be preserved for Lots factor");
        Assert.That(position, Is.EqualTo(0.0),
            $"FortunaSect (Lots) should return 0.0, got {position}");
    }

    [Test]
    public void SingleCoord_MundaneFactorReturnsZero()
    {
        if (!SeAvailable()) Assert.Ignore("Swiss Ephemeris DLL not available.");

        var request = MakeRequest([Factors.Ascendant]);
        var (jd, position) = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(
            request, Coordinates.Longitude);

        Assert.That(jd, Is.EqualTo(JulianDay), "Julian day must be preserved for Mundane factor");
        Assert.That(position, Is.EqualTo(0.0),
            $"Mundane factor should return 0.0, got {position}");
    }

    // MARK: - Heliocentric

    private static CalcRequest MakeHelioRequest(List<Factors> factors) => new(
        JulianDay,
        factors,
        HouseSystemId,
        2,
        GeoLat,
        GeoLon,
        0.0,
        TestConfig with { ObserverPosition = ObserverPositions.Heliocentric });

    [Test]
    public void Helio_GeocentricOnlyFactorsAreSkipped()
    {
        if (!SeAvailable()) Assert.Ignore("Swiss Ephemeris DLL not available.");

        var factors = new List<Factors>(AstronCalcOrchestrator.GeocentricOnlyFactors) { Factors.Mars, Factors.Earth };
        var chart   = AstronCalcOrchestrator.PerformCalculation(MakeHelioRequest(factors));

        foreach (var factor in AstronCalcOrchestrator.GeocentricOnlyFactors)
            Assert.That(chart.Coordinates.ContainsKey(factor), Is.False, $"{factor} should be skipped");
        Assert.That(chart.Coordinates.ContainsKey(Factors.Mars), Is.True);
        Assert.That(chart.Coordinates.ContainsKey(Factors.Earth), Is.True);
    }

    [Test]
    public void Geo_GeocentricOnlyFactorsAreCalculated()
    {
        if (!SeAvailable()) Assert.Ignore("Swiss Ephemeris DLL not available.");

        var chart = AstronCalcOrchestrator.PerformCalculation(MakeRequest([Factors.NorthNode, Factors.BlackSun]));
        Assert.That(chart.Coordinates.ContainsKey(Factors.NorthNode), Is.True);
        Assert.That(chart.Coordinates.ContainsKey(Factors.BlackSun), Is.True);
    }

    [Test]
    public void Helio_EarthIsOppositeGeocentricSun()
    {
        if (!SeAvailable()) Assert.Ignore("Swiss Ephemeris DLL not available.");

        var helio = AstronCalcOrchestrator.PerformCalculation(MakeHelioRequest([Factors.Earth]));
        var geo   = AstronCalcOrchestrator.PerformCalculation(MakeRequest([Factors.Sun]));
        var earth = helio.Coordinates[Factors.Earth].Ecliptical[0].MainPos;
        var sun   = geo.Coordinates[Factors.Sun].Ecliptical[0].MainPos;
        var diff  = Math.Abs((earth - sun + 360.0) % 360.0 - 180.0);
        Assert.That(diff, Is.LessThan(0.01), $"Earth {earth}, Sun {sun}");
    }

    [Test]
    public void Geo_EarthIsSkipped()
    {
        if (!SeAvailable()) Assert.Ignore("Swiss Ephemeris DLL not available.");

        var chart = AstronCalcOrchestrator.PerformCalculation(MakeRequest([Factors.Earth, Factors.Sun]));
        Assert.That(chart.Coordinates.ContainsKey(Factors.Earth), Is.False);
        Assert.That(chart.Coordinates.ContainsKey(Factors.Sun), Is.True);
    }

    [Test]
    public void Geo_SingleCoord_EarthReturnsZero()
    {
        if (!SeAvailable()) Assert.Ignore("Swiss Ephemeris DLL not available.");

        var (_, position) = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(
            MakeRequest([Factors.Earth]), Coordinates.Longitude);
        Assert.That(position, Is.EqualTo(0.0));
    }

    [Test]
    public void Helio_SingleCoord_GeocentricOnlyFactorReturnsZero()
    {
        if (!SeAvailable()) Assert.Ignore("Swiss Ephemeris DLL not available.");

        foreach (var factor in new[] { Factors.NorthNode, Factors.Sun, Factors.Moon })
        {
            var (_, position) = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(
                MakeHelioRequest([factor]), Coordinates.Longitude);
            Assert.That(position, Is.EqualTo(0.0), $"{factor}");
        }
    }

    [Test]
    public void SingleCoord_EmptyFactorsReturnsZero()
    {
        var request = MakeRequest([]);
        var (jd, position) = AstronCalcOrchestrator.PerformSingleCoordinateCalculation(
            request, Coordinates.Longitude);

        Assert.That(jd, Is.EqualTo(JulianDay), "Julian day must be preserved for empty factors");
        Assert.That(position, Is.EqualTo(0.0),
            $"Empty factors should return 0.0, got {position}");
    }

    [TestCase(LunarNodeTypes.MeanNode, 10)]
    [TestCase(LunarNodeTypes.TrueNode, 11)]
    public void LunarNodes_FollowConfiguredNodeType(LunarNodeTypes nodeType, int expectedSeId)
    {
        if (!SeAvailable()) Assert.Ignore("Swiss Ephemeris DLL not available.");

        var request = new CalcRequest(JulianDay, [Factors.NorthNode, Factors.SouthNode], HouseSystemId, 2,
            GeoLat, GeoLon, 0.0, TestConfig with { LunarNodeType = nodeType });
        var chart = AstronCalcOrchestrator.PerformCalculation(request);

        var expected = SEWrapper.CalculateFactorPosition(JulianDay, expectedSeId, 2)!.MainPos;
        var north = chart.Coordinates[Factors.NorthNode].Ecliptical[0].MainPos;
        var south = chart.Coordinates[Factors.SouthNode].Ecliptical[0].MainPos;
        Assert.That(north, Is.EqualTo(expected).Within(1e-6), $"North node for {nodeType}");
        Assert.That(south, Is.EqualTo((expected + 180.0) % 360.0).Within(1e-6), $"South node for {nodeType}");
    }
}
