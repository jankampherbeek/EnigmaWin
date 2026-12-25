// EphemerisPositionsTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Periods.LongTimeEphemeris;
using EnigmaWin.Sources.Features.Periods.MonthlyEphemeris;
using EnigmaWintest.TestSupport;

namespace EnigmaWinTest.Features.Periods;

/// <summary>Positions in the monthly and the long time ephemeris.</summary>
[TestFixture]
public class EphemerisPositionsTests
{
    private const double Jd = 2461041.5; // 2026/1/1 0:00 UT
    private static readonly Factors[] Tested = [Factors.Sun, Factors.Moon, Factors.Mars, Factors.NorthNode, Factors.PersephoneRam];

    [SetUp]
    public void SetUp() => SeTestSetup.Initialize();

    private static IReadOnlyDictionary<Factors, double> LongTime(double jd, Factors[] factors,
        LongTimeEphemerisCoordinate coordinate, Ayanamshas ayanamsha,
        ObserverPositions observer = ObserverPositions.Geocentric) =>
        LongTimeEphemerisOrchestrator.RunAsync(jd, jd, 1.0, factors, coordinate, observer, ayanamsha,
            new Progress<LongTimeEphemerisProgress>(), CancellationToken.None).GetAwaiter().GetResult()[0].Values;

    private static double Offset(Ayanamshas ayanamsha)
    {
        SEWrapper.SetAyanamsha(ayanamsha.SeId());
        return SEWrapper.GetAyanamshaOffset(Jd);
    }

    private static double Difference(double tropical, double sidereal) => (tropical - sidereal + 360.0) % 360.0;

    [TestCase(Ayanamshas.Lahiri)]
    [TestCase(Ayanamshas.Fagan)]
    public void LongTime_SiderealLongitude_SubtractsTheAyanamshaOnce(Ayanamshas ayanamsha)
    {
        var tropical = LongTime(Jd, Tested, LongTimeEphemerisCoordinate.Longitude, Ayanamshas.Tropical);
        var sidereal = LongTime(Jd, Tested, LongTimeEphemerisCoordinate.Longitude, ayanamsha);
        var offset = Offset(ayanamsha);
        foreach (var factor in Tested)
            Assert.That(Difference(tropical[factor], sidereal[factor]), Is.EqualTo(offset).Within(0.01), factor.ToString());
    }

    [Test]
    public void LongTime_Heliocentric_SubtractsTheAyanamshaOnce()
    {
        Factors[] factors = [Factors.Earth, Factors.Mars, Factors.Pluto];
        var tropical = LongTime(Jd, factors, LongTimeEphemerisCoordinate.Longitude, Ayanamshas.Tropical, ObserverPositions.Heliocentric);
        var sidereal = LongTime(Jd, factors, LongTimeEphemerisCoordinate.Longitude, Ayanamshas.Lahiri, ObserverPositions.Heliocentric);
        var offset = Offset(Ayanamshas.Lahiri);
        foreach (var factor in factors)
            Assert.That(Difference(tropical[factor], sidereal[factor]), Is.EqualTo(offset).Within(0.01), factor.ToString());
    }

    [Test]
    public void Monthly_SiderealPositions_SubtractTheAyanamshaOnceFromLongitudeOnly()
    {
        var tropical = MonthlyEphemerisCalculator.Calculate(2026, 1, Tested, Ayanamshas.Tropical, ObserverPositions.Geocentric)[0];
        var sidereal = MonthlyEphemerisCalculator.Calculate(2026, 1, Tested, Ayanamshas.Lahiri, ObserverPositions.Geocentric)[0];
        var offset = Offset(Ayanamshas.Lahiri);
        foreach (var factor in Tested)
        {
            var (t, s) = (tropical.Positions[factor], sidereal.Positions[factor]);
            Assert.That(Difference(t.Longitude, s.Longitude), Is.EqualTo(offset).Within(0.01), factor.ToString());
            Assert.That(s.RightAscension, Is.EqualTo(t.RightAscension).Within(1e-6), factor.ToString());
            Assert.That(s.Declination, Is.EqualTo(t.Declination).Within(1e-6), factor.ToString());
        }
    }

    /// <summary>On this day Persephone (Ram) passes from 360 to 0 degrees.</summary>
    [Test]
    public void SpeedInLongitude_HasNoJumpAtZeroDegrees()
    {
        const double jd = 2454228.5; // 2007/5/8
        Factors[] factors = [Factors.PersephoneRam];
        var speed = LongTime(jd, factors, LongTimeEphemerisCoordinate.SpeedLongitude, Ayanamshas.Tropical)[Factors.PersephoneRam];
        var monthly = MonthlyEphemerisCalculator.Calculate(2007, 5, factors, Ayanamshas.Tropical, ObserverPositions.Geocentric)
            .Single(r => Math.Abs(r.JulianDay - jd) < 1e-6).Positions[Factors.PersephoneRam].SpeedLongitude;
        Assert.That(Math.Abs(speed), Is.LessThan(0.1));
        Assert.That(monthly, Is.EqualTo(speed).Within(1e-9));
    }

    [Test]
    public void LongTime_FactorWithoutEphemerisForTheDate_IsLeftOut()
    {
        var values = LongTime(1757584.5, [Factors.Sun, Factors.Chiron], LongTimeEphemerisCoordinate.Longitude, Ayanamshas.Tropical);
        Assert.That(values.Keys, Is.EqualTo(new[] { Factors.Sun }));
    }
}
