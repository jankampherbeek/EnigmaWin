// CompositeOrchestratorTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Shared.Conversion;
using EnigmaWin.Sources.Features.Synastry;
using EnigmaWintest.TestSupport;

namespace EnigmaWintest.Features.Synastry;

/// <summary>Composite charts in a sidereal zodiac and in polar regions.</summary>
[TestFixture]
[Category(SeTestSetup.Integration)]
public class CompositeOrchestratorTests
{
    private const double ArcMinute = 1.0 / 60.0;
    private const double FirstJd = 2432412.2708333335;   // 1947-08-14 18:30 UT
    private const double SecondJd = 2436065.5;           // ten years later
    private static readonly (double Latitude, double Longitude) Enschede = (52.218056, 6.895556);
    private static readonly (double Latitude, double Longitude) Tromso = (69.649167, 18.955278);
    private static readonly List<Factors> TestFactors = [Factors.Sun, Factors.Moon, Factors.Mars, Factors.Jupiter];
    private static readonly int Placidus = HouseSystems.Placidus.SeId();

    [SetUp]
    public void SetUp() => SeTestSetup.Initialize();

    private static FullChart Chart(double julianDay, (double Latitude, double Longitude) location,
        Ayanamshas ayanamsha = Ayanamshas.Tropical)
    {
        var config = CalculationConfig.Default with { HouseSystem = HouseSystems.Placidus, Ayanamsha = ayanamsha };
        var request = new CalcRequest(julianDay, TestFactors, Placidus, 258,
            location.Latitude, location.Longitude, 0.0, config);
        return AstronCalcOrchestrator.PerformCalculation(request);
    }

    private static FullChart Composite(Ayanamshas ayanamsha, CompositeHouseMethod method)
    {
        var charts = new[] { Chart(FirstJd, Enschede, ayanamsha), Chart(SecondJd, Enschede, ayanamsha) };
        return CompositeOrchestrator.Calculate(charts, Placidus, method, ayanamsha);
    }

    private static double AyanamshaAtMeanJd()
    {
        SEWrapper.SetAyanamsha(Ayanamshas.Lahiri.SeId());
        return SEWrapper.GetAyanamshaOffset((FirstJd + SecondJd) / 2.0);
    }

    private static void ExpectSidereal(FullCuspPosition sidereal, FullCuspPosition tropical, double ayanamsha, string label)
    {
        var expectedLongitude = RangeUtil.ValueToRange(tropical.Longitude - ayanamsha, 0.0, 360.0);
        Assert.That(SeTestSetup.AngularDifference(sidereal.Longitude, expectedLongitude), Is.LessThan(ArcMinute), $"{label} longitude");
        Assert.That(SeTestSetup.AngularDifference(sidereal.RightAscension, tropical.RightAscension), Is.LessThan(ArcMinute), $"{label} right ascension");
        Assert.That(Math.Abs(sidereal.Declination - tropical.Declination), Is.LessThan(ArcMinute), $"{label} declination");
    }

    // ── Sidereal zodiac ──────────────────────────────────────────────────────

    [Test]
    public void SiderealCompositeFactorsKeepTheirEquatorialPositions()
    {
        var tropical = Composite(Ayanamshas.Tropical, new CompositeHouseMethod.MidpointsOnly());
        var sidereal = Composite(Ayanamshas.Lahiri, new CompositeHouseMethod.MidpointsOnly());
        var ayanamsha = AyanamshaAtMeanJd();

        Assert.Multiple(() =>
        {
            foreach (var factor in TestFactors)
            {
                var trop = tropical.Coordinates[factor];
                var sid = sidereal.Coordinates[factor];
                var expectedLongitude = RangeUtil.ValueToRange(trop.Ecliptical[0].MainPos - ayanamsha, 0.0, 360.0);
                Assert.That(SeTestSetup.AngularDifference(sid.Ecliptical[0].MainPos, expectedLongitude), Is.LessThan(ArcMinute), $"{factor} longitude");
                Assert.That(SeTestSetup.AngularDifference(sid.Equatorial[0].MainPos, trop.Equatorial[0].MainPos), Is.LessThan(ArcMinute), $"{factor} right ascension");
                Assert.That(Math.Abs(sid.Equatorial[0].Deviation - trop.Equatorial[0].Deviation), Is.LessThan(ArcMinute), $"{factor} declination");
            }
        });
    }

    [Test]
    public void SiderealMidpointHousesKeepTheirEquatorialPositions()
    {
        var tropical = Composite(Ayanamshas.Tropical, new CompositeHouseMethod.MidpointsOnly());
        var sidereal = Composite(Ayanamshas.Lahiri, new CompositeHouseMethod.MidpointsOnly());
        var ayanamsha = AyanamshaAtMeanJd();

        Assert.Multiple(() =>
        {
            ExpectSidereal(sidereal.HousePositions.Ascendant, tropical.HousePositions.Ascendant, ayanamsha, "ascendant");
            ExpectSidereal(sidereal.HousePositions.Midheaven, tropical.HousePositions.Midheaven, ayanamsha, "MC");
            foreach (var (sid, trop, index) in sidereal.HousePositions.Cusps.Zip(tropical.HousePositions.Cusps, Enumerable.Range(1, 36)))
                ExpectSidereal(sid, trop, ayanamsha, $"cusp {index}");
        });
    }

    [Test]
    public void SiderealReferenceLocationHousesUseTheTropicalArmc()
    {
        var method = new CompositeHouseMethod.ReferenceLocation(Enschede.Latitude, Enschede.Longitude);
        var tropical = Composite(Ayanamshas.Tropical, method);
        var sidereal = Composite(Ayanamshas.Lahiri, method);
        var ayanamsha = AyanamshaAtMeanJd();

        Assert.Multiple(() =>
        {
            Assert.That(Math.Abs(sidereal.SiderealTime - tropical.SiderealTime), Is.LessThan(ArcMinute / 15.0));
            ExpectSidereal(sidereal.HousePositions.Ascendant, tropical.HousePositions.Ascendant, ayanamsha, "ascendant");
            ExpectSidereal(sidereal.HousePositions.Midheaven, tropical.HousePositions.Midheaven, ayanamsha, "MC");
            Assert.That(sidereal.HousePositions.Cusps, Has.Length.EqualTo(12));
            foreach (var (sid, trop, index) in sidereal.HousePositions.Cusps.Zip(tropical.HousePositions.Cusps, Enumerable.Range(1, 36)))
                ExpectSidereal(sid, trop, ayanamsha, $"cusp {index}");
        });
    }

    [Test]
    public void TropicalCompositeIsTheDefault()
    {
        var charts = new[] { Chart(FirstJd, Enschede), Chart(SecondJd, Enschede) };
        var byDefault = CompositeOrchestrator.Calculate(charts, Placidus, new CompositeHouseMethod.MidpointsOnly());
        var explicitly = CompositeOrchestrator.Calculate(charts, Placidus, new CompositeHouseMethod.MidpointsOnly(), Ayanamshas.Tropical);
        Assert.That(byDefault.Coordinates[Factors.Sun].Equatorial[0].MainPos,
            Is.EqualTo(explicitly.Coordinates[Factors.Sun].Equatorial[0].MainPos));
    }

    // ── Polar regions ────────────────────────────────────────────────────────

    [Test]
    public void ReferenceLocationInPolarRegionFallsBackToPorphyry()
    {
        var polar = Composite(Ayanamshas.Tropical, new CompositeHouseMethod.ReferenceLocation(Tromso.Latitude, Tromso.Longitude));
        var regular = Composite(Ayanamshas.Tropical, new CompositeHouseMethod.ReferenceLocation(Enschede.Latitude, Enschede.Longitude));
        Assert.Multiple(() =>
        {
            Assert.That(polar.HousePositions.PorphyryFallback, Is.True);
            Assert.That(polar.HousePositions.Cusps, Has.Length.EqualTo(12));
            Assert.That(polar.HousePositions.Ascendant.Longitude, Is.Not.EqualTo(0.0));
            Assert.That(regular.HousePositions.PorphyryFallback, Is.False);
        });
    }

    [Test]
    public void MidpointHousesReportFallbackOfAPolarChart()
    {
        var charts = new[] { Chart(FirstJd, Tromso), Chart(SecondJd, Enschede) };
        var result = CompositeOrchestrator.Calculate(charts, Placidus, new CompositeHouseMethod.MidpointsOnly());
        Assert.That(result.HousePositions.PorphyryFallback, Is.True);
    }
}
