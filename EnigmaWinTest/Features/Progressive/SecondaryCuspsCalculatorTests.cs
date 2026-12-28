// SecondaryCuspsCalculatorTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Collections.Generic;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Progressive;
using EnigmaWin.Sources.Features.Progressive.TransitSecDir;
using EnigmaWintest.TestSupport;

namespace EnigmaWintest.Features.Progressive;

/// <summary>Progressed house cusps for secondary directions.</summary>
[TestFixture]
[Category(SeTestSetup.Integration)]
public class SecondaryCuspsCalculatorTests
{
    private const double NatalJd = 2455197.5;
    private const double GeoLat  = 52.21805555555556;
    private const double GeoLon  = 6.895555555555555;
    private const double Delta   = 0.0001;
    private static readonly int Placidus = HouseSystems.Placidus.SeId();

    private static readonly CalculationConfig Config =
        CalculationConfig.Default with { HouseSystem = HouseSystems.Placidus, Ayanamsha = Ayanamshas.Tropical };

    [SetUp]
    public void SetUp() => SeTestSetup.Initialize();

    private static FullChart Radix(CalculationConfig? config = null)
    {
        var request = new CalcRequest(NatalJd, new List<Factors> { Factors.Sun, Factors.Moon }, Placidus, 258,
            GeoLat, GeoLon, 0.0, config ?? Config);
        return AstronCalcOrchestrator.PerformCalculation(request);
    }

    private static SecondaryCuspPositions? Calculate(SecondaryCuspMethods method, FullChart radix, double ageInYears,
        CalculationConfig? config = null) =>
        SecondaryCuspsCalculator.Calculate(method, radix, GeoLat, GeoLon, config ?? Config,
            NatalJd, NatalJd + ageInYears * ProgressiveConstants.TropicalYear);

    [Test]
    public void NoCuspsReturnsNull()
    {
        Assert.That(Calculate(SecondaryCuspMethods.None, Radix(), 30.0), Is.Null);
    }

    [TestCase(SecondaryCuspMethods.Naibod)]
    [TestCase(SecondaryCuspMethods.SolarArc)]
    [TestCase(SecondaryCuspMethods.Quotidian)]
    public void AllMethodsReturnTheRadixCuspsAtAgeZero(SecondaryCuspMethods method)
    {
        var radix = Radix();
        var cusps = Calculate(method, radix, 0.0)!;
        Assert.Multiple(() =>
        {
            Assert.That(cusps.Cusps, Has.Length.EqualTo(12));
            Assert.That(SeTestSetup.AngularDifference(cusps.Mc.Longitude, radix.HousePositions.Midheaven.Longitude), Is.LessThan(Delta), "MC");
            Assert.That(SeTestSetup.AngularDifference(cusps.Ascendant.Longitude, radix.HousePositions.Ascendant.Longitude), Is.LessThan(Delta), "Asc");
            for (var i = 0; i < cusps.Cusps.Length; i++)
                Assert.That(SeTestSetup.AngularDifference(cusps.Cusps[i].Longitude, radix.HousePositions.Cusps[i].Longitude),
                    Is.LessThan(Delta), $"cusp {i + 1}");
        });
    }

    /// <summary>Nutation must be handled in the same way as for the radix.</summary>
    [TestCase(SecondaryCuspMethods.Naibod)]
    [TestCase(SecondaryCuspMethods.SolarArc)]
    [TestCase(SecondaryCuspMethods.Quotidian)]
    public void AllMethodsReturnTheSiderealRadixCuspsAtAgeZero(SecondaryCuspMethods method)
    {
        var config = Config with { Ayanamsha = Ayanamshas.Lahiri };
        var radix = Radix(config);
        var cusps = Calculate(method, radix, 0.0, config)!;
        Assert.Multiple(() =>
        {
            Assert.That(SeTestSetup.AngularDifference(cusps.Mc.Longitude, radix.HousePositions.Midheaven.Longitude), Is.LessThan(Delta), "MC");
            Assert.That(SeTestSetup.AngularDifference(cusps.Ascendant.Longitude, radix.HousePositions.Ascendant.Longitude), Is.LessThan(Delta), "Asc");
            for (var i = 0; i < cusps.Cusps.Length; i++)
                Assert.That(SeTestSetup.AngularDifference(cusps.Cusps[i].Longitude, radix.HousePositions.Cusps[i].Longitude),
                    Is.LessThan(Delta), $"cusp {i + 1}");
        });
    }

    [Test]
    public void NaibodMovesRamcWithTheNaibodKey()
    {
        const double age = 30.0;
        var radix = Radix();
        var cusps = Calculate(SecondaryCuspMethods.Naibod, radix, age)!;
        var (ramc, _) = new SEWrapper().EclipticToEquatorial([cusps.Mc.Longitude, 0.0], radix.Obliquity);
        var expected = radix.HousePositions.Midheaven.RightAscension + age * ProgressiveConstants.Naibod;
        Assert.That(SeTestSetup.AngularDifference(ramc, expected), Is.LessThan(Delta));
    }

    [Test]
    public void SolarArcMovesMcWithTheSecondarySolarArc()
    {
        const double age = 30.0;
        var radix = Radix();
        var cusps = Calculate(SecondaryCuspMethods.SolarArc, radix, age)!;
        var secondarySun = ProgressiveCalculator.PerformCalculation(
            new ProgressiveCalcRequest(NatalJd + age, ProgressiveMethods.SecDir), Config, [Factors.Sun])[Factors.Sun].Longitude;
        var radixSun = radix.Coordinates[Factors.Sun].Ecliptical[0].MainPos;
        var expected = radix.HousePositions.Midheaven.Longitude + (secondarySun - radixSun);
        Assert.That(SeTestSetup.AngularDifference(cusps.Mc.Longitude, expected), Is.LessThan(Delta));
    }

    [Test]
    public void QuotidianCuspsEqualTheHousesForTheSecondaryMoment()
    {
        const double age = 30.0;
        var cusps = Calculate(SecondaryCuspMethods.Quotidian, Radix(), age)!;
        var houses = new SEWrapper().CalculateHouseResult(NatalJd + age, 0, GeoLat, GeoLon, HouseSystems.Placidus.SeId());
        Assert.Multiple(() =>
        {
            Assert.That(SeTestSetup.AngularDifference(cusps.Mc.Longitude, houses.Ascmc[1]), Is.LessThan(Delta));
            Assert.That(SeTestSetup.AngularDifference(cusps.Cusps[1].Longitude, houses.Cusps[2]), Is.LessThan(Delta));
        });
    }
}
