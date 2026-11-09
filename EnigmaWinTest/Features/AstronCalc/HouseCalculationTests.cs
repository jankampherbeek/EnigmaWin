// HouseCalculationTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Linq;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Shared.Conversion;
using EnigmaWintest.TestSupport;

namespace EnigmaWintest.Features.AstronCalc;

/// <summary>Sidereal houses and the Porphyry fallback in polar regions, through the complete chart calculation.</summary>
[TestFixture]
[Category(SeTestSetup.Integration)]
public class HouseCalculationTests
{
    private const double ArcSecond = 1.0 / 3600.0;

    // New Delhi, 1947-08-14 18:30 UT (reference case new-delhi-1947-lahiri-wholesign).
    private const double DelhiJd = 2432412.2708333335, DelhiLat = 28.613889, DelhiLon = 77.209;
    // Tromsø, 1999-12-21 12:00 UT (reference case tromso-1999-placidus-polar).
    private const double TromsoJd = 2451534.0, TromsoLat = 69.649167, TromsoLon = 18.955278;

    [SetUp]
    public void SetUp() => SeTestSetup.Initialize();

    private static FullChart Calculate(double julianDay, double latitude, double longitude,
        HouseSystems houseSystem, Ayanamshas ayanamsha = Ayanamshas.Tropical)
    {
        var config = CalculationConfig.Default with { HouseSystem = houseSystem, Ayanamsha = ayanamsha };
        var request = new CalcRequest(julianDay, [Factors.Sun], houseSystem.SeId(), 258,
            latitude, longitude, 0.0, config);
        return AstronCalcOrchestrator.PerformCalculation(request);
    }

    private static (FullCuspPosition Tropical, FullCuspPosition Sidereal)[] Pairs(FullChart tropical, FullChart sidereal) =>
        new[] { (tropical.HousePositions.Ascendant, sidereal.HousePositions.Ascendant),
                (tropical.HousePositions.Midheaven, sidereal.HousePositions.Midheaven) }
            .Concat(tropical.HousePositions.Cusps.Zip(sidereal.HousePositions.Cusps))
            .ToArray();

    // ── Sidereal houses ──────────────────────────────────────────────────────

    [Test]
    public void SiderealHousesDifferFromTropicalByTheAyanamsha()
    {
        var tropical = Calculate(DelhiJd, DelhiLat, DelhiLon, HouseSystems.Placidus);
        var sidereal = Calculate(DelhiJd, DelhiLat, DelhiLon, HouseSystems.Placidus, Ayanamshas.Lahiri);
        SEWrapper.SetAyanamsha(Ayanamshas.Lahiri.SeId());
        var ayanamsha = SEWrapper.GetAyanamshaOffset(DelhiJd);

        // Swiss Ephemeris calculates sidereal houses without nutation (13″ for this date),
        // while swe_get_ayanamsa_ut includes it; a tolerance of 1′ covers that.
        const double tolerance = 1.0 / 60.0;
        Assert.That(sidereal.HousePositions.Cusps, Has.Length.EqualTo(12));
        Assert.Multiple(() =>
        {
            foreach (var (trop, sid) in Pairs(tropical, sidereal))
            {
                var expected = RangeUtil.ValueToRange(trop.Longitude - ayanamsha, 0.0, 360.0);
                Assert.That(SeTestSetup.AngularDifference(sid.Longitude, expected), Is.LessThan(tolerance),
                    $"expected {expected}, got {sid.Longitude}");
            }
        });
    }

    [Test]
    public void AscendantOfIndianIndependenceIsInTaurus()
    {
        // The chart of Indian independence has its ascendant at about 7°46′ Taurus sidereal (Lahiri).
        var chart = Calculate(DelhiJd, DelhiLat, DelhiLon, HouseSystems.Placidus, Ayanamshas.Lahiri);
        Assert.That(chart.HousePositions.Ascendant.Longitude, Is.EqualTo(30.0 + 7.0 + 46.0 / 60.0).Within(0.1));
    }

    [Test]
    public void SiderealHousesKeepTheirEquatorialPositions()
    {
        // RA and declination of a point do not depend on the zodiac.
        var tropical = Calculate(DelhiJd, DelhiLat, DelhiLon, HouseSystems.Regiomontanus);
        var sidereal = Calculate(DelhiJd, DelhiLat, DelhiLon, HouseSystems.Regiomontanus, Ayanamshas.Lahiri);
        Assert.Multiple(() =>
        {
            foreach (var (trop, sid) in Pairs(tropical, sidereal))
            {
                Assert.That(SeTestSetup.AngularDifference(trop.RightAscension, sid.RightAscension), Is.LessThan(ArcSecond));
                Assert.That(Math.Abs(trop.Declination - sid.Declination), Is.LessThan(ArcSecond));
                Assert.That(SeTestSetup.AngularDifference(trop.Horizontal.Azimuth, sid.Horizontal.Azimuth), Is.LessThan(ArcSecond));
            }
        });
    }

    [Test]
    public void WholeSignHousesStartAtTheSiderealSignOfTheAscendant()
    {
        var chart = Calculate(DelhiJd, DelhiLat, DelhiLon, HouseSystems.WholeSign, Ayanamshas.Lahiri);
        var cusps = chart.HousePositions.Cusps.Select(c => c.Longitude);
        Assert.That(cusps, Is.EqualTo(Enumerable.Range(0, 12).Select(i => (i + 1) % 12 * 30.0)));   // 30, 60, ... 330, 0
    }

    [Test]
    public void EqualAriesHousesStartAtSiderealAries()
    {
        var chart = Calculate(DelhiJd, DelhiLat, DelhiLon, HouseSystems.EqualAries, Ayanamshas.Lahiri);
        Assert.That(chart.HousePositions.Cusps[0].Longitude, Is.EqualTo(0.0));
    }

    // ── Polar regions ────────────────────────────────────────────────────────

    [TestCase(HouseSystems.Placidus)]
    [TestCase(HouseSystems.Koch)]
    [TestCase(HouseSystems.Gauquelin)]
    [TestCase(HouseSystems.SunShine)]
    public void PolarRegionsFallBackToPorphyry(HouseSystems houseSystem)
    {
        Assert.Multiple(() =>
        {
            foreach (var latitude in new[] { TromsoLat, -TromsoLat })
            {
                var porphyry = Calculate(TromsoJd, latitude, TromsoLon, HouseSystems.Porphyri);
                var chart = Calculate(TromsoJd, latitude, TromsoLon, houseSystem);

                Assert.That(chart.HousePositions.PorphyryFallback, Is.True, $"{houseSystem} at {latitude}");
                Assert.That(chart.HousePositions.Cusps, Has.Length.EqualTo(12));
                foreach (var (act, exp) in chart.HousePositions.Cusps.Zip(porphyry.HousePositions.Cusps))
                    Assert.That(SeTestSetup.AngularDifference(act.Longitude, exp.Longitude), Is.LessThan(ArcSecond));
                Assert.That(SeTestSetup.AngularDifference(chart.HousePositions.Ascendant.Longitude,
                    porphyry.HousePositions.Ascendant.Longitude), Is.LessThan(ArcSecond));
                Assert.That(SeTestSetup.AngularDifference(chart.HousePositions.Midheaven.Longitude,
                    porphyry.HousePositions.Midheaven.Longitude), Is.LessThan(ArcSecond));
                Assert.That(chart.HousePositions.Ascendant.Longitude, Is.Not.EqualTo(0.0));
            }
        });
    }

    [Test]
    public void PolarFallbackAlsoWorksForSiderealCharts()
    {
        var chart = Calculate(TromsoJd, TromsoLat, TromsoLon, HouseSystems.Placidus, Ayanamshas.Lahiri);
        var porphyry = Calculate(TromsoJd, TromsoLat, TromsoLon, HouseSystems.Porphyri, Ayanamshas.Lahiri);
        Assert.That(chart.HousePositions.PorphyryFallback, Is.True);
        Assert.That(SeTestSetup.AngularDifference(chart.HousePositions.Cusps[1].Longitude,
            porphyry.HousePositions.Cusps[1].Longitude), Is.LessThan(ArcSecond));
    }

    [TestCase(HouseSystems.Regiomontanus)]
    [TestCase(HouseSystems.Campanus)]
    [TestCase(HouseSystems.Porphyri)]
    [TestCase(HouseSystems.EqualAsc)]
    public void OtherHouseSystemsWorkInPolarRegions(HouseSystems houseSystem)
    {
        var chart = Calculate(TromsoJd, TromsoLat, TromsoLon, houseSystem);
        Assert.That(chart.HousePositions.PorphyryFallback, Is.False);
        Assert.That(chart.HousePositions.Cusps, Has.Length.EqualTo(12));
    }

    [Test]
    public void NoFallbackOutsidePolarRegions()
    {
        var chart = Calculate(TromsoJd, 66.0, TromsoLon, HouseSystems.Placidus);
        Assert.That(chart.HousePositions.PorphyryFallback, Is.False);
    }

    [Test]
    public void GauquelinOutsidePolarRegionsKeeps36Sectors()
    {
        var chart = Calculate(DelhiJd, DelhiLat, DelhiLon, HouseSystems.Gauquelin);
        Assert.That(chart.HousePositions.PorphyryFallback, Is.False);
        Assert.That(chart.HousePositions.Cusps, Has.Length.EqualTo(36));
    }
}
