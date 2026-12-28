// SolarReturnOrchestratorTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Progressive.Solar;
using EnigmaWintest.TestSupport;

namespace EnigmaWintest.Features.Progressive;

/// <summary>Solar return with and without parallax (topocentric Sun); same cases as the Apple tests.</summary>
[TestFixture]
[Category(SeTestSetup.Integration)]
public class SolarReturnOrchestratorTests
{
    private const double BirthJd  = 2455197.5;
    private const double BirthLat = 52.21805555555556;
    private const double BirthLon = 6.895555555555555;
    private const int    TopocentricFlags = 2 + 256 + 32768;   // SEFLG_SWIEPH | SEFLG_SPEED | SEFLG_TOPOCTR

    [SetUp]
    public void SetUp() => SeTestSetup.Initialize();

    private static SolarReturnOrchestrator.Result Calculate(bool parallax, double geoLon, double geoLat) =>
        SolarReturnOrchestrator.Calculate(BirthJd, 10, false, geoLon, geoLat, UserConfiguration.Default,
            useParallax: parallax, birthLon: BirthLon, birthLat: BirthLat, birthHeight: 0.0);

    [Test]
    public void WithoutParallax_GeocentricSunReturnsToRadixLongitude()
    {
        var result = Calculate(false, BirthLon, BirthLat);
        Assert.That(Math.Abs(result.SolarSunLongitude - result.RadixSunLongitude), Is.LessThan(1e-6));
    }

    [Test]
    public void WithParallax_TopocentricSunAtSolarLocationReturnsToTopocentricRadixSun()
    {
        const double solarLon = -74.0, solarLat = 40.7;
        var result = Calculate(true, solarLon, solarLat);

        SEWrapper.SetTopocentric(BirthLon, BirthLat, 0.0);
        var radixTopo = SEWrapper.CalculateFactorPosition(BirthJd, 0, TopocentricFlags)!.MainPos;
        SEWrapper.SetTopocentric(solarLon, solarLat, 0.0);
        var solarTopo = SEWrapper.CalculateFactorPosition(result.SolarJd, 0, TopocentricFlags)!.MainPos;

        Assert.That(Math.Abs(result.RadixSunLongitude - radixTopo), Is.LessThan(1e-9));
        Assert.That(Math.Abs(solarTopo - radixTopo), Is.LessThan(1e-6));
    }

    [Test]
    public void Parallax_ShiftsTheMomentByLessThanAFewMinutes()
    {
        var without = Calculate(false, BirthLon, BirthLat);
        var with    = Calculate(true, BirthLon, BirthLat);
        var shiftMinutes = Math.Abs(with.SolarJd - without.SolarJd) * 1440.0;
        Assert.That(shiftMinutes, Is.GreaterThan(0.0));
        Assert.That(shiftMinutes, Is.LessThan(10.0));
    }

    [Test]
    public void SiderealReturn_MomentUsesSiderealSun_PositionsStayTropicalWithTropicalConfig()
    {
        var result = SolarReturnOrchestrator.Calculate(BirthJd, 10, true, BirthLon, BirthLat,
            UserConfiguration.Default, useParallax: false, birthLon: BirthLon, birthLat: BirthLat, birthHeight: 0.0);

        Assert.That(Math.Abs(result.SolarSunLongitude - result.RadixSunLongitude), Is.LessThan(1e-6));
        var tropicalSun = SEWrapper.CalculateFactorPosition(result.SolarJd, 0, 2 + 256)!.MainPos;
        var positionSun = result.Positions[Factors.Sun].Longitude;
        Assert.That(Math.Abs(positionSun - tropicalSun), Is.LessThan(1e-6));
        Assert.That(Math.Abs(positionSun - result.SolarSunLongitude), Is.GreaterThan(20.0));
        Assert.That(result.ReturnAyanamsha, Is.EqualTo(Ayanamshas.Fagan));
    }

    /// <summary>January 1950 and July 1950: fast and slow Sun.</summary>
    [TestCase(2433282.5)]
    [TestCase(2433465.5)]
    public void SiderealConfig_ReturnIsAlwaysSidereal(double birth)
    {
        SolarReturnOrchestrator.Result Solar(bool useSidereal, Ayanamshas ayanamsha) =>
            SolarReturnOrchestrator.Calculate(birth, 74, useSidereal, BirthLon, BirthLat, new UserConfiguration
                { CalculationConfig = CalculationConfig.Default with { Ayanamsha = ayanamsha } });

        var without = Solar(false, Ayanamshas.Lahiri);
        var with    = Solar(true, Ayanamshas.Lahiri);
        Assert.That(with.SolarJd, Is.EqualTo(without.SolarJd));
        Assert.That(without.ReturnAyanamsha, Is.EqualTo(Ayanamshas.Lahiri));
        var radixSun = SEWrapper.CalculateFactorPosition(birth, 0, 2 + 256, Ayanamshas.Lahiri)!.MainPos;
        Assert.That(without.Positions[Factors.Sun].Longitude, Is.EqualTo(radixSun).Within(1e-6));
        Assert.That(without.SolarSunLongitude, Is.EqualTo(without.RadixSunLongitude).Within(1e-6));

        // With a tropical configuration the choice does matter: about one day after 74 years of precession.
        var tropical       = Solar(false, Ayanamshas.Tropical);
        var siderealReturn = Solar(true, Ayanamshas.Tropical);
        Assert.That(siderealReturn.SolarSunLongitude, Is.EqualTo(siderealReturn.RadixSunLongitude).Within(1e-6));
        Assert.That(siderealReturn.SolarJd - tropical.SolarJd, Is.EqualTo(1.05).Within(0.1));
        Assert.That(siderealReturn.SolarJd, Is.EqualTo(with.SolarJd).Within(0.01));
    }

    [Test]
    public void SolarMethods_SiderealAndParallaxFlags()
    {
        Assert.That(SolarMethods.TropicalParallax.IsSidereal(), Is.False);
        Assert.That(SolarMethods.TropicalParallax.UsesParallax(), Is.True);
        Assert.That(SolarMethods.TropicalNoParallax.IsSidereal(), Is.False);
        Assert.That(SolarMethods.TropicalNoParallax.UsesParallax(), Is.False);
        Assert.That(SolarMethods.SiderealParallax.IsSidereal(), Is.True);
        Assert.That(SolarMethods.SiderealParallax.UsesParallax(), Is.True);
        Assert.That(SolarMethods.SiderealNoParallax.IsSidereal(), Is.True);
        Assert.That(SolarMethods.SiderealNoParallax.UsesParallax(), Is.False);
    }
}
