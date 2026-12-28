// SiderealFeaturesTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.BlaSchema;
using EnigmaWin.Sources.Features.BlaSchema.UI;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Periods.Eclipses;
using EnigmaWin.Sources.Features.Periods.Eclipses.API;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Declinations;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Declinations.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.VSP;
using EnigmaWin.Sources.Features.Shared.Conversion;
using EnigmaWin.Sources.Features.Shared.Glyphs;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWintest.TestSupport;

namespace EnigmaWintest.Features.AstronCalc;

/// <summary>Eclipses and Venus Star Points use the zodiac (tropical or sidereal) of the configuration; the BLA schema and the declination diagram are always tropical.</summary>
[TestFixture]
[Category(SeTestSetup.Integration)]
public class SiderealFeaturesTests
{
    private const double NatalJd = 2455197.5;
    /// <summary>Lahiri ayanamsha for the dates in these tests, in degrees; it changes about 0.014 degrees per year.</summary>
    private const double Lahiri = 24.0;

    [SetUp]
    public void SetUp() => SeTestSetup.Initialize();

    private static double Difference(double tropical, double sidereal) => (tropical - sidereal + 360.0) % 360.0;

    private static FullChart Chart(Ayanamshas ayanamsha, List<Factors> factors) =>
        AstronCalcOrchestrator.PerformCalculation(new CalcRequest(NatalJd, factors, HouseSystems.Placidus.SeId(), 258,
            52.2, 6.9, 0.0, CalculationConfig.Default with { HouseSystem = HouseSystems.Placidus, Ayanamsha = ayanamsha }));

    [Test]
    public void EclipsesAreTheSameWithLongitudesShiftedByTheAyanamsha()
    {
        List<EclipseEvent> Find(Ayanamshas ayanamsha) => EclipsesOrchestrator.FindEclipses(
            NatalJd, NatalJd + 730.0, EclipseSearchType.All, 6.9, 52.2, ayanamsha: ayanamsha);
        var tropical = Find(Ayanamshas.Tropical);
        var sidereal = Find(Ayanamshas.Lahiri);
        Assert.That(tropical, Is.Not.Empty);
        Assert.That(sidereal.Select(e => e.DisplayJD), Is.EqualTo(tropical.Select(e => e.DisplayJD)));
        foreach (var (t, s) in tropical.Zip(sidereal))
            Assert.That(Difference(t.Longitude, s.Longitude), Is.EqualTo(Lahiri).Within(0.1));
    }

    [Test]
    public void VenusStarPointsAreTheSameConjunctionsWithLongitudesShiftedByTheAyanamsha()
    {
        var tropical = VspCalculator.Calculate(NatalJd);
        var sidereal = VspCalculator.Calculate(NatalJd, Ayanamshas.Lahiri);
        Assert.That(tropical, Has.Count.EqualTo(5));
        Assert.That(sidereal.Select(p => p.Jd), Is.EqualTo(tropical.Select(p => p.Jd)));
        foreach (var (t, s) in tropical.Zip(sidereal))
            Assert.That(Difference(t.Longitude, s.Longitude), Is.EqualTo(Lahiri).Within(0.1));
    }

    [Test]
    public void LongitudeEquivalentsAreCalculatedTropicallyAndThenShiftedByTheAyanamsha()
    {
        List<Factors> factors = [Factors.Sun, Factors.Moon, Factors.Mercury, Factors.Venus, Factors.Mars,
            Factors.Jupiter, Factors.Saturn];
        var factorConfig = new FactorConfig(factors.Concat([Factors.Ascendant, Factors.Mc])
            .Select(f => new FactorSettings(f, IsUsed: true, IsDrawn: true)).ToList());
        var siderealChart = Chart(Ayanamshas.Lahiri, factors);
        var tropical = DeclinationsOrchestrator.LongitudeEquivalents(
            Chart(Ayanamshas.Tropical, factors), factorConfig);
        var sidereal = DeclinationsOrchestrator.LongitudeEquivalents(siderealChart, factorConfig, Ayanamshas.Lahiri);
        var offset = SEWrapper.SiderealOffset(NatalJd, Ayanamshas.Lahiri);
        Assert.That(offset, Is.EqualTo(Lahiri).Within(0.1));
        Assert.That(tropical, Has.Count.EqualTo(9));
        Assert.That(sidereal.Select(e => e.Factor), Is.EqualTo(tropical.Select(e => e.Factor)));
        foreach (var (t, s) in tropical.Zip(sidereal))
        {
            Assert.That(Difference(t.LongitudeEquivalent, s.LongitudeEquivalent), Is.EqualTo(offset).Within(0.001), $"{t.Factor}");
            Assert.That(s.IsOutOfBounds, Is.EqualTo(t.IsOutOfBounds));
        }
        // The Sun has no latitude, so its equivalent is the same as its longitude.
        Assert.That(sidereal[0].LongitudeEquivalent,
            Is.EqualTo(siderealChart.Coordinates[Factors.Sun].Ecliptical[0].MainPos).Within(0.01));
    }

    [Test]
    public void DeclinationDiagramIsAlwaysTropical()
    {
        List<DeclDiagramItem> Items(Ayanamshas ayanamsha)
        {
            var context = new ConfigContext
            {
                ActiveConfig = new UserConfiguration
                    { CalculationConfig = CalculationConfig.Default with { Ayanamsha = ayanamsha } }
            };
            var viewModel = new DeclinationDiagramViewModel(new Rosetta(), context);
            viewModel.LoadChart(Chart(ayanamsha, [Factors.Sun, Factors.Moon]));
            return viewModel.DiagramItems.ToList();
        }
        var tropical = Items(Ayanamshas.Tropical);
        var sidereal = Items(Ayanamshas.Lahiri);
        Assert.That(tropical.Select(i => i.Factor), Does.Contain(Factors.Sun).And.Contain(Factors.Moon));
        Assert.That(sidereal.Select(i => i.Factor), Is.EqualTo(tropical.Select(i => i.Factor)));
        foreach (var (t, s) in tropical.Zip(sidereal))
        {
            Assert.That(s.Longitude, Is.EqualTo(t.Longitude).Within(0.001), $"{t.Factor}");
            Assert.That(s.Declination, Is.EqualTo(t.Declination).Within(0.001), $"{t.Factor}");
        }
    }

    [TestCase(Ayanamshas.Tropical)]
    [TestCase(Ayanamshas.Lahiri)]
    public void BlaModelIsAlwaysTropical(Ayanamshas ayanamsha)
    {
        var chart = Chart(Ayanamshas.Tropical, [Factors.Sun]);
        var named = new NamedChart(Guid.NewGuid(), "Test", Chart(ayanamsha, [Factors.Sun]), 52.2, 6.9, 0.0);
        var result = new BlaSchemaModel().Calculate(named, new Rosetta(), HouseSystems.Placidus,
            BlaApogeeCorrectionType.Duval, false, false, false, false);

        var sun = chart.Coordinates[Factors.Sun].Ecliptical[0].MainPos;
        var cusp = chart.HousePositions.Cusps[0].Longitude;
        Assert.Multiple(() =>
        {
            Assert.That(result.Positions[0].PositionText, Is.EqualTo(PositionInDegreesConversion.DoubleToDms(sun % 30.0)));
            Assert.That(result.Positions[0].SignGlyph, Is.EqualTo(GlyphSelector.GetGlyphForSign((Signs)((int)(sun / 30.0) + 1))));
            Assert.That(result.HousePositions[0].PositionText, Is.EqualTo(PositionInDegreesConversion.DoubleToDms(cusp % 30.0)));
            Assert.That(result.HousePositions[0].SignGlyph, Is.EqualTo(GlyphSelector.GetGlyphForSign((Signs)((int)(cusp / 30.0) + 1))));
        });
    }
}
