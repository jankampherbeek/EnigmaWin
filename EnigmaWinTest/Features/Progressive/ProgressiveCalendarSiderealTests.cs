// ProgressiveCalendarSiderealTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Progressive;
using EnigmaWin.Sources.Features.Progressive.ProgressiveCalendar;
using EnigmaWintest.TestSupport;

namespace EnigmaWintest.Features.Progressive;

/// <summary>The Progressive Calendar uses the zodiac of the radix (tropical or sidereal) for progressive longitudes.</summary>
[TestFixture]
[Category(SeTestSetup.Integration)]
public class ProgressiveCalendarSiderealTests
{
    private const double NatalJd = 2455197.5;
    private const double GeoLat  = 52.21805555555556;
    private const double GeoLon  = 6.895555555555555;
    /// <summary>Length of the sidereal year in days.</summary>
    private const double SiderealYear = 365.256363;
    private static readonly int Placidus = HouseSystems.Placidus.SeId();

    private static readonly CalculationConfig Config =
        CalculationConfig.Default with { HouseSystem = HouseSystems.Placidus, Ayanamsha = Ayanamshas.Lahiri };

    [SetUp]
    public void SetUp() => SeTestSetup.Initialize();

    private static ProgressiveCalendarResult Run(ProgressiveCalendarTechnique technique, double startJd, double endJd)
    {
        var request = new CalcRequest(NatalJd, new List<Factors> { Factors.Sun }, Placidus, 258, GeoLat, GeoLon, 0.0, Config);
        var radix = AstronCalcOrchestrator.PerformCalculation(request);
        var orchestrator = new ProgressiveCalendarOrchestrator(NatalJd, radix, LunarNodeTypes.MeanNode,
            new ProgressiveCalendarRadixLocation(GeoLat, GeoLon, Config));
        var toggles = new ProgressiveCalendarEventKindToggles
        {
            AspectsToRadix = true,
            ParallelsToRadix = false,
            AspectsProgToProg = false,
            ParallelsProgToProg = false,
            CuspConjunctions = false,
            RetrogradeDirectStations = false,
            OobEnterExit = false,
            DeclinationExtremes = false
        };
        return orchestrator.FindEvents(startJd, endJd,
            [new ProgressiveCalendarSelection(technique, [Factors.Sun])],
            [Factors.Sun], [Aspects.Conjunction], 1.0, 1.0, 1.0, toggles);
    }

    /// <summary>Stations keep their date in a sidereal zodiac, only the longitude is sidereal.</summary>
    [TestCase(ProgressiveCalendarTechnique.Transit, 800.0)]
    [TestCase(ProgressiveCalendarTechnique.SecondaryDirection, 36500.0)]
    public void StationsDoNotDependOnTheZodiac(ProgressiveCalendarTechnique technique, double period)
    {
        var toggles = new ProgressiveCalendarEventKindToggles
        {
            AspectsToRadix = false,
            ParallelsToRadix = false,
            AspectsProgToProg = false,
            ParallelsProgToProg = false,
            CuspConjunctions = false,
            RetrogradeDirectStations = true,
            OobEnterExit = false,
            DeclinationExtremes = false
        };

        IReadOnlyList<ProgressiveCalendarEvent> Stations(Ayanamshas ayanamsha)
        {
            var config = Config with { Ayanamsha = ayanamsha };
            var request = new CalcRequest(NatalJd, new List<Factors> { Factors.Sun }, Placidus, 258, GeoLat, GeoLon, 0.0, config);
            var orchestrator = new ProgressiveCalendarOrchestrator(NatalJd, AstronCalcOrchestrator.PerformCalculation(request),
                LunarNodeTypes.MeanNode, new ProgressiveCalendarRadixLocation(GeoLat, GeoLon, config));
            return orchestrator.FindEvents(NatalJd, NatalJd + period,
                [new ProgressiveCalendarSelection(technique, [Factors.Mercury, Factors.Saturn, Factors.Pluto])],
                [Factors.Sun], [Aspects.Conjunction], 1.0, 1.0, 1.0, toggles).Events;
        }

        var tropical = Stations(Ayanamshas.Tropical);
        var sidereal = Stations(Ayanamshas.Lahiri);
        Assert.That(tropical, Is.Not.Empty);
        Assert.That(sidereal.Select(e => e.JulianDay), Is.EqualTo(tropical.Select(e => e.JulianDay)));
        foreach (var (t, s) in tropical.Zip(sidereal))
            Assert.That((t.Longitude - s.Longitude + 360.0) % 360.0, Is.EqualTo(24.0).Within(0.1));
    }

    /// <summary>The apogee according to Duval has the same longitude as in a chart, and no declination.</summary>
    [TestCase(Ayanamshas.Tropical)]
    [TestCase(Ayanamshas.Lahiri)]
    public void ApogeeDuvalMatchesTheChart(Ayanamshas ayanamsha)
    {
        var config = Config with { Ayanamsha = ayanamsha };
        FullChart Chart(double jd) => AstronCalcOrchestrator.PerformCalculation(new CalcRequest(jd,
            new List<Factors> { Factors.Sun, Factors.ApogeeDuval }, Placidus, 258, GeoLat, GeoLon, 0.0, config));

        var result = new ProgressiveCalendarOrchestrator(NatalJd, Chart(NatalJd), LunarNodeTypes.MeanNode,
                new ProgressiveCalendarRadixLocation(GeoLat, GeoLon, config))
            .FindEvents(NatalJd, NatalJd + 800.0,
                [new ProgressiveCalendarSelection(ProgressiveCalendarTechnique.Transit, [Factors.ApogeeDuval])],
                [Factors.Sun, Factors.ApogeeDuval], [Aspects.Conjunction, Aspects.Square], 1.0, 1.0, 1.0,
                new ProgressiveCalendarEventKindToggles());

        Assert.That(result.Events.Any(e => e.Kind is RetrogradeStationKind or DirectStationKind), Is.True);
        Assert.That(result.Events.Any(e => e.Kind is CuspConjunctionKind), Is.True);
        Assert.That(result.Events.All(e => e.Kind is RetrogradeStationKind or DirectStationKind or CuspConjunctionKind), Is.True);
        Assert.That(result.Episodes, Is.Not.Empty);
        Assert.That(result.Episodes.All(e => e.Kind is AspectToRadixKind), Is.True);
        foreach (var e in result.Events)
        {
            var expected = Chart(e.JulianDay).Coordinates[Factors.ApogeeDuval].Ecliptical[0];
            Assert.That(SeTestSetup.AngularDifference(e.Longitude, expected.MainPos), Is.LessThan(0.0001));
            if (e.Kind is not CuspConjunctionKind)
                Assert.That(Math.Abs(expected.MainPosSpeed), Is.LessThan(0.001));
        }
    }

    [Test]
    public void TransitingSunReturnsToTheSiderealRadixSunAfterOneSiderealYear()
    {
        var result = Run(ProgressiveCalendarTechnique.Transit, NatalJd + 10.0, NatalJd + 400.0);
        // With tropical progressive longitudes against a sidereal radix the return would be about 24 days early.
        Assert.That(result.Episodes, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(Math.Abs(result.Episodes[0].ExactJD - (NatalJd + SiderealYear)), Is.LessThan(0.1));
            Assert.That(result.Episodes[0].BecomesExact, Is.True);
        });
    }

    /// <summary>A factor without ephemeris data for the period must not block the calculation or show up at 0 degrees.</summary>
    [Test]
    public void FactorOutsideItsCalculablePeriodIsLeftOut()
    {
        const double jd = 1757584.5; // 100 CE
        var request = new CalcRequest(jd, new List<Factors> { Factors.Sun }, Placidus, 258, GeoLat, GeoLon, 0.0, Config);
        var orchestrator = new ProgressiveCalendarOrchestrator(jd, AstronCalcOrchestrator.PerformCalculation(request),
            LunarNodeTypes.MeanNode, new ProgressiveCalendarRadixLocation(GeoLat, GeoLon, Config));
        Factors[] factors = [Factors.Sun, Factors.Chiron];
        var result = orchestrator.FindEvents(jd, jd + 400.0,
            [new ProgressiveCalendarSelection(ProgressiveCalendarTechnique.Transit, factors),
             new ProgressiveCalendarSelection(ProgressiveCalendarTechnique.SecondaryDirection, factors),
             new ProgressiveCalendarSelection(ProgressiveCalendarTechnique.SymbolicDirection, factors)],
            factors, [Aspects.Conjunction], 1.0, 1.0, 1.0, new ProgressiveCalendarEventKindToggles());
        Assert.That(result.Episodes, Is.Not.Empty);
        Assert.That(string.Join(" ", result.Episodes) + string.Join(" ", result.Events), Does.Not.Contain("Chiron"));
    }

    [Test]
    public void SecondarySunStartsConjunctTheSiderealRadixSun()
    {
        var result = Run(ProgressiveCalendarTechnique.SecondaryDirection, NatalJd + 10.0,
            NatalJd + 10.0 * ProgressiveConstants.TropicalYear);
        // With tropical progressive longitudes against a sidereal radix the secondary Sun would be
        // about 24 degrees away and never in orb.
        Assert.That(result.Episodes, Has.Count.EqualTo(1));
        Assert.Multiple(() =>
        {
            Assert.That(result.Episodes[0].EnterJD, Is.Null);
            Assert.That(result.Episodes[0].ExitJD, Is.Not.Null);
        });
    }
}
