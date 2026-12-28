// SkippedFactorsTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Collections.Generic;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWintest.TestSupport;

namespace EnigmaWintest.Features.AstronCalc;

/// <summary>Factors without meaning for the observer position are skipped and reported in SkippedFactors.</summary>
[TestFixture]
[Category(SeTestSetup.Integration)]
public class SkippedFactorsTests
{
    [SetUp]
    public void SetUp() => SeTestSetup.Initialize();

    private static FullChart Calculate(List<Factors> factors, ObserverPositions observer,
        Ayanamshas ayanamsha = Ayanamshas.Tropical)
    {
        var config = CalculationConfig.Default with { ObserverPosition = observer, Ayanamsha = ayanamsha };
        var request = new CalcRequest(2461041.5, factors, HouseSystems.Placidus.SeId(), 258,
            52.218056, 6.895556, 0.0, config);
        return AstronCalcOrchestrator.PerformCalculation(request);
    }

    [Test]
    public void HeliocentricChartReportsSunMoonAndNodeAsSkipped()
    {
        var chart = Calculate([Factors.Sun, Factors.Moon, Factors.Mercury, Factors.Earth, Factors.NorthNode],
            ObserverPositions.Heliocentric);
        Assert.Multiple(() =>
        {
            Assert.That(chart.SkippedFactors, Is.EqualTo(new[] { Factors.Sun, Factors.Moon, Factors.NorthNode }));
            Assert.That(chart.OmittedFactors, Is.Null);
            Assert.That(chart.Coordinates.ContainsKey(Factors.Sun), Is.False);
            Assert.That(chart.Coordinates.ContainsKey(Factors.Earth), Is.True);
        });
    }

    [TestCase(ObserverPositions.Geocentric)]
    [TestCase(ObserverPositions.Heliocentric)]
    public void ZeroAriesIsOnlyPartOfATropicalChart(ObserverPositions observer)
    {
        var tropical = Calculate([Factors.Mars, Factors.ZeroAries], observer);
        var sidereal = Calculate([Factors.Mars, Factors.ZeroAries], observer, Ayanamshas.Lahiri);
        Assert.Multiple(() =>
        {
            Assert.That(tropical.Coordinates[Factors.ZeroAries].Ecliptical[0].MainPos, Is.EqualTo(0.0));
            Assert.That(sidereal.Coordinates.Keys, Is.EqualTo(new[] { Factors.Mars }));
            Assert.That(sidereal.SkippedFactors, Is.Null);
            Assert.That(sidereal.OmittedFactors, Is.Null);
        });
    }

    [Test]
    public void GeocentricChartReportsNothingAsSkipped()
    {
        // Earth has no geocentric position and is skipped, but that needs no message.
        var chart = Calculate([Factors.Sun, Factors.Moon, Factors.Earth], ObserverPositions.Geocentric);
        Assert.Multiple(() =>
        {
            Assert.That(chart.SkippedFactors, Is.Null);
            Assert.That(chart.Coordinates.ContainsKey(Factors.Earth), Is.False);
        });
    }
}
