// FormulaFactorPositionsTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Progressive;
using EnigmaWin.Sources.Features.Progressive.PreNatal;
using EnigmaWin.Sources.Features.Progressive.ProgressiveCalendar;
using EnigmaWin.Sources.Features.Progressive.ProgressiveCalendar.UI;
using EnigmaWintest.TestSupport;

namespace EnigmaWintest.Features.Progressive;

/// <summary>Factors with their own calculation (not the Swiss Ephemeris) in Prenatal and the Progressive Calendar.</summary>
[TestFixture]
[Category(SeTestSetup.Integration)]
public class FormulaFactorPositionsTests
{
    private const double NatalJd = 2455197.5;

    private static readonly Factors[] FormulaFactors =
    [
        Factors.PersephoneRam, Factors.HermesRam, Factors.DemeterRam, Factors.PersephoneCarteret, Factors.VulcanusCarteret,
        Factors.Priapus, Factors.PriapusKoch, Factors.Dragon, Factors.Beast, Factors.SouthNode, Factors.BlackSun, Factors.Diamond,
        Factors.ApogeeDuval, Factors.PriapusDuval, Factors.PriapusInterpolated
    ];

    private static readonly Factors[] RamFactors = [Factors.PersephoneRam, Factors.HermesRam, Factors.DemeterRam];

    private static readonly Factors[] NoDeclination =
        [Factors.PersephoneCarteret, Factors.VulcanusCarteret, Factors.ApogeeDuval, Factors.PriapusDuval];

    [SetUp]
    public void SetUp() => SeTestSetup.Initialize();

    private static CalculationConfig Config(Ayanamshas ayanamsha) => CalculationConfig.Default with
    {
        HouseSystem = HouseSystems.Placidus, Ayanamsha = ayanamsha, LunarNodeType = LunarNodeTypes.TrueNode
    };

    private static FullChart Chart(double jd, Ayanamshas ayanamsha = Ayanamshas.Tropical) =>
        AstronCalcOrchestrator.PerformCalculation(new CalcRequest(jd, FormulaFactors.Append(Factors.Sun).ToList(),
            HouseSystems.Placidus.SeId(), 258, 52.0, 7.0, 0.0, Config(ayanamsha)));

    [Test]
    public void AllFactorsWithAGeocentricMotionCanBeSelected()
    {
        Factors[] excluded =
        [
            Factors.Earth, Factors.Ascendant, Factors.Mc, Factors.EastPoint, Factors.Vertex, Factors.ZeroAries,
            Factors.FortunaSect, Factors.FortunaNoSect, Factors.LogTimeScale, Factors.AgePoint
        ];
        var expected = FactorsExtensions.StandardOrder.Where(f => !excluded.Contains(f)).ToArray();
        Assert.That(PreNatalOrchestrator.SelectableFactors, Is.EqualTo(expected));
        Assert.That(ProgressiveCalendarViewModel.SelectableFactors, Is.EqualTo(expected));
        Assert.That(expected.Where(FormulaFactorPositions.AppliesTo), Is.EquivalentTo(FormulaFactors));
    }

    [TestCase(Ayanamshas.Tropical)]
    [TestCase(Ayanamshas.Lahiri)]
    public void PositionsAreTheSameAsInAChart(Ayanamshas ayanamsha)
    {
        var positions = new FormulaFactorPositions(LunarNodeTypes.TrueNode, ayanamsha);
        foreach (var jd in new[] { NatalJd, 2433282.5, 2470000.25 })
        {
            var chart = Chart(jd, ayanamsha);
            foreach (var factor in FormulaFactors)
            {
                var expected = chart.Coordinates[factor];
                Assert.That(SeTestSetup.AngularDifference(positions.Longitude(factor, jd), expected.Ecliptical[0].MainPos),
                    Is.LessThan(1e-6), $"{factor}");
                Assert.That(positions.Declination(factor, jd), Is.EqualTo(expected.Equatorial[0].Deviation).Within(1e-6), $"{factor}");
                if (FormulaFactorPositions.HasStations(factor))
                    Assert.That(positions.LongitudeSpeed(factor, jd), Is.EqualTo(expected.Ecliptical[0].MainPosSpeed).Within(0.01), $"{factor}");
            }
        }
    }

    /// <summary>Planets of the School of Ram have stations and aspects, fixed pairs have no aspects.</summary>
    [Test]
    public void PrenatalSupportsAllFormulaFactors()
    {
        var moments = PreNatalOrchestrator.Calculate(NatalJd, NatalJd - 273.217,
            [Factors.Sun, .. FormulaFactors], [Aspects.Conjunction, Aspects.Square, Aspects.Opposition],
            useAspects: true, useEclipses: false, useIngresses: true, useRetroDirect: true, LunarNodeTypes.TrueNode);
        var stationFactors = new HashSet<Factors>();
        var aspectFactors  = new HashSet<Factors>();
        foreach (var moment in moments)
        {
            if (moment.Kind is AspectKind aspect)
            {
                aspectFactors.Add(aspect.Factor1);
                aspectFactors.Add(aspect.Factor2);
                Assert.That(ImplicitAspects.IsImplicit(aspect.Factor1, aspect.Factor2), Is.False);
                continue;
            }
            Factors? station = moment.Kind switch
            {
                DirectKind direct         => direct.Factor,
                RetrogradeKind retrograde => retrograde.Factor,
                _                         => null
            };
            if (station is not { } factor) continue;
            stationFactors.Add(factor);
            Assert.That(SeTestSetup.AngularDifference(moment.Longitude1, Chart(moment.PrenatalJD).Coordinates[factor].Ecliptical[0].MainPos),
                Is.LessThan(1e-4), $"{factor}");
        }
        Assert.That(RamFactors, Is.SubsetOf(stationFactors));
        Assert.That(stationFactors.Overlaps([Factors.BlackSun, Factors.Diamond, Factors.PersephoneCarteret, Factors.VulcanusCarteret]), Is.False);
        Assert.That(FormulaFactors, Is.SubsetOf(aspectFactors));
    }

    /// <summary>Radix factors that are not in the chart are calculated, zero Aries only in the tropical zodiac.</summary>
    [TestCase(Ayanamshas.Tropical)]
    [TestCase(Ayanamshas.Lahiri)]
    public void CalendarSupportsRadixPoints(Ayanamshas ayanamsha)
    {
        var isTropical = ayanamsha == Ayanamshas.Tropical;
        Factors[] selected =
        [
            Factors.Moon, Factors.PersephoneRam, Factors.HermesRam, Factors.DemeterRam, Factors.ApogeeDuval, Factors.Chiron,
            Factors.Ascendant, Factors.Mc, Factors.EastPoint, Factors.Vertex, Factors.ZeroAries,
            Factors.FortunaSect, Factors.FortunaNoSect
        ];
        var points = selected.Where(f => isTropical || f != Factors.ZeroAries).ToArray();
        Factors[] excluded = [Factors.Earth, Factors.LogTimeScale, Factors.AgePoint];
        Assert.That(ProgressiveCalendarOrchestrator.SelectableRadixFactors(ayanamsha),
            Is.EqualTo(FactorsExtensions.StandardOrder.Where(f => !excluded.Contains(f) && (isTropical || f != Factors.ZeroAries))));

        var withPoints = AstronCalcOrchestrator.PerformCalculation(new CalcRequest(NatalJd,
            [Factors.Sun, .. points], HouseSystems.Placidus.SeId(), 258, 52.0, 7.0, 0.0, Config(ayanamsha)));
        var sunChart = AstronCalcOrchestrator.PerformCalculation(new CalcRequest(NatalJd, [Factors.Sun],
            HouseSystems.Placidus.SeId(), 258, 52.0, 7.0, 0.0, Config(ayanamsha)));
        var result = new ProgressiveCalendarOrchestrator(NatalJd, sunChart, LunarNodeTypes.TrueNode,
                new ProgressiveCalendarRadixLocation(52.0, 7.0, Config(ayanamsha)))
            .FindEvents(NatalJd, NatalJd + 366.0,
                [new ProgressiveCalendarSelection(ProgressiveCalendarTechnique.Transit, [Factors.Sun])],
                selected, [Aspects.Square], 1.0, 0.5, 1.0, new ProgressiveCalendarEventKindToggles { CuspConjunctions = false });
        foreach (var point in points)
        {
            var exact = result.Episodes.Where(e => e.Factor2 == point && e.Kind is AspectToRadixKind && e.BecomesExact).ToList();
            Assert.That(exact, Has.Count.GreaterThanOrEqualTo(2), $"{point}");
            var radixLongitude = withPoints.Coordinates[point].Ecliptical[0].MainPos;
            foreach (var episode in exact)
            {
                var sun = Chart(episode.ExactJD, ayanamsha).Coordinates[Factors.Sun].Ecliptical[0].MainPos;
                Assert.That(SeTestSetup.AngularDifference(sun, radixLongitude), Is.EqualTo(90.0).Within(0.001), $"{point}");
            }
        }
        var parallels = result.Episodes.Where(e => e.Kind is ParallelToRadixKind or ContraParallelToRadixKind).ToList();
        Assert.That(parallels.Any(e => e.Factor2 == Factors.Ascendant), Is.True);
        Assert.That(result.Episodes.Any(e => e.Factor2 == Factors.ZeroAries), Is.EqualTo(isTropical));
        Assert.That(parallels.Any(e => e.Factor2 == Factors.ZeroAries), Is.False);
    }

    /// <summary>Events match a chart; fixed pairs and unknown declinations are left out.</summary>
    [TestCase(Ayanamshas.Tropical)]
    [TestCase(Ayanamshas.Lahiri)]
    public void CalendarSupportsAllFormulaFactors(Ayanamshas ayanamsha)
    {
        var result = new ProgressiveCalendarOrchestrator(NatalJd, Chart(NatalJd, ayanamsha), LunarNodeTypes.TrueNode,
                new ProgressiveCalendarRadixLocation(52.0, 7.0, Config(ayanamsha)))
            .FindEvents(NatalJd, NatalJd + 400.0,
                [new ProgressiveCalendarSelection(ProgressiveCalendarTechnique.Transit, FormulaFactors)],
                [Factors.Sun, Factors.PersephoneRam, Factors.ApogeeDuval], [Aspects.Conjunction, Aspects.Opposition],
                1.0, 0.5, 1.0, new ProgressiveCalendarEventKindToggles());
        var stationFactors = new HashSet<Factors>();
        foreach (var e in result.Events)
        {
            var (factor, needsDeclination) = e.Kind switch
            {
                RetrogradeStationKind k => (k.Factor, false),
                DirectStationKind k     => (k.Factor, false),
                CuspConjunctionKind k   => (k.Factor, false),
                ZeroDeclinationKind k   => (k.Factor, true),
                MaxDeclinationKind k    => (k.Factor, true),
                OobEnterKind k          => (k.Factor, true),
                OobExitKind k           => (k.Factor, true),
                _                       => throw new InvalidOperationException($"{e.Kind}")
            };
            if (e.Kind is RetrogradeStationKind or DirectStationKind) stationFactors.Add(factor);
            if (needsDeclination) Assert.That(NoDeclination, Does.Not.Contain(factor));
            Assert.That(SeTestSetup.AngularDifference(e.Longitude, Chart(e.JulianDay, ayanamsha).Coordinates[factor].Ecliptical[0].MainPos),
                Is.LessThan(1e-4), $"{e.Kind}");
        }
        Assert.That(RamFactors, Is.SubsetOf(stationFactors));
        Assert.That(stationFactors.Overlaps([Factors.BlackSun, Factors.Diamond]), Is.False);
        Assert.That(result.Episodes.Any(e => e.Factor1 == Factors.PersephoneRam && e.Factor2 == Factors.PersephoneRam), Is.True);
        foreach (var episode in result.Episodes)
        {
            if (episode.Kind is AspectProgToProgKind or ParallelProgToProgKind or ContraParallelProgToProgKind)
                Assert.That(ImplicitAspects.IsImplicit(episode.Factor1, episode.Factor2), Is.False);
            if (episode.Kind is not (AspectToRadixKind or AspectProgToProgKind))
                Assert.That(NoDeclination.Contains(episode.Factor1) || NoDeclination.Contains(episode.Factor2), Is.False);
        }
    }
}
