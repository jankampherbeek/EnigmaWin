// SiderealAndPeriodTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Periods.CyclesAstronomical;
using EnigmaWin.Sources.Features.Periods.MonthlyEphemeris;
using EnigmaWintest.TestSupport;

namespace EnigmaWinTest.Features.AstronCalc;

/// <summary>Sidereal positions, speeds and calculable periods for all factors in a chart.</summary>
[TestFixture]
[Category(SeTestSetup.Integration)]
public class SiderealAndPeriodTests
{
    private const double Jd = 2461041.5; // 2026/1/1 0:00 UT
    private static readonly Factors[] All = Enum.GetValues<Factors>()
        .Where(f => f.CalculationType() is not (CalculationTypes.Mundane or CalculationTypes.ZodiacFixed or CalculationTypes.Unknown))
        .Where(f => f is not (Factors.LogTimeScale or Factors.AgePoint or Factors.Earth)).ToArray();

    [SetUp]
    public void SetUp() => SeTestSetup.Initialize();

    private static FullChart Chart(double jd, Ayanamshas ayanamsha = Ayanamshas.Tropical,
        ProjectionTypes projection = ProjectionTypes.TwoDimensional,
        ObserverPositions observer = ObserverPositions.Geocentric) =>
        AstronCalcOrchestrator.PerformCalculation(new CalcRequest(jd, All.ToList(),
            (int)HouseSystems.Placidus.SeId(), 0, 52.0, 7.0, 0.0,
            CalculationConfig.Default with { Ayanamsha = ayanamsha, ProjectionType = projection, ObserverPosition = observer }));

    private static double Difference(double a, double b) => (a - b + 540.0) % 360.0 - 180.0;

    [TestCase(ProjectionTypes.TwoDimensional, ObserverPositions.Geocentric)]
    [TestCase(ProjectionTypes.ObliqueLongitude, ObserverPositions.Geocentric)]
    [TestCase(ProjectionTypes.TwoDimensional, ObserverPositions.Topocentric)]
    public void SiderealChart_SubtractsTheAyanamshaOnceFromLongitudeOnly(ProjectionTypes projection, ObserverPositions observer)
    {
        var tropical = Chart(Jd, Ayanamshas.Tropical, projection, observer);
        var sidereal = Chart(Jd, Ayanamshas.Lahiri, projection, observer);
        SEWrapper.SetAyanamsha(Ayanamshas.Lahiri.SeId());
        var offset = SEWrapper.GetAyanamshaOffset(Jd);
        Assert.That(sidereal.Coordinates.Keys, Is.EquivalentTo(tropical.Coordinates.Keys));
        Assert.Multiple(() =>
        {
            foreach (var (factor, t) in tropical.Coordinates)
            {
                var s = sidereal.Coordinates[factor];
                Assert.That(Difference(t.Ecliptical[0].MainPos, s.Ecliptical[0].MainPos), Is.EqualTo(offset).Within(0.01), $"{factor} longitude");
                Assert.That(Difference(t.Equatorial[0].MainPos, s.Equatorial[0].MainPos), Is.EqualTo(0.0).Within(0.01), $"{factor} right ascension");
                Assert.That(s.Equatorial[0].Deviation, Is.EqualTo(t.Equatorial[0].Deviation).Within(0.01), $"{factor} declination");
            }
        });
    }

    [Test]
    public void OppositePoints_HaveTheRightDeclinationAndLatitudeSpeed()
    {
        var (before, now, after) = (Chart(Jd - 0.05), Chart(Jd), Chart(Jd + 0.05));
        Assert.Multiple(() =>
        {
            foreach (var factor in new[] { Factors.SouthNode, Factors.Priapus, Factors.PriapusKoch, Factors.PriapusInterpolated })
            {
                var expected = (after.Coordinates[factor].Equatorial[0].Deviation - before.Coordinates[factor].Equatorial[0].Deviation) / 0.1;
                Assert.That(now.Coordinates[factor].Equatorial[0].DeviationSpeed, Is.EqualTo(expected).Within(0.005), factor.ToString());
                var expectedLat = (after.Coordinates[factor].Ecliptical[0].Deviation - before.Coordinates[factor].Ecliptical[0].Deviation) / 0.1;
                Assert.That(now.Coordinates[factor].Ecliptical[0].DeviationSpeed, Is.EqualTo(expectedLat).Within(0.005), $"{factor} latitude");
            }
        });
    }

    /// <summary>Dragon and Beast are at 90 degrees from the lunar node, in longitude and also in right ascension and declination.</summary>
    [Test]
    public void DragonAndBeast_AreAtNinetyDegreesFromTheNode()
    {
        var (before, chart, after) = (Chart(Jd - 0.05), Chart(Jd), Chart(Jd + 0.05));
        var node = chart.Coordinates[Factors.NorthNode].Ecliptical[0].MainPos;
        Assert.Multiple(() =>
        {
            foreach (var (factor, distance) in new[] { (Factors.Dragon, 90.0), (Factors.Beast, -90.0) })
            {
                var position = chart.Coordinates[factor];
                var (ecl, equ) = (position.Ecliptical[0], position.Equatorial[0]);
                var (ra, decl) = new SEWrapper().EclipticToEquatorial([node + distance, ecl.Deviation], chart.Obliquity);
                Assert.That(Difference(ecl.MainPos, node), Is.EqualTo(distance).Within(1e-6), $"{factor} longitude");
                Assert.That(Difference(equ.MainPos, ra), Is.EqualTo(0.0).Within(1e-6), $"{factor} right ascension");
                Assert.That(equ.Deviation, Is.EqualTo(decl).Within(1e-6), $"{factor} declination");
                // In 2026 the node is in Pisces: Dragon is far north and Beast far south
                Assert.That(equ.Deviation * Math.Sign(distance), Is.GreaterThan(27.0), $"{factor} declination");
                var speed = (after.Coordinates[factor].Equatorial[0].Deviation - before.Coordinates[factor].Equatorial[0].Deviation) / 0.1;
                Assert.That(equ.DeviationSpeed, Is.EqualTo(speed).Within(0.002), $"{factor} declination speed");
            }
        });
    }

    /// <summary>On this day Persephone (Ram) passes from 360 to 0 degrees.</summary>
    [Test]
    public void SpeedInLongitude_HasNoJumpAtZeroDegrees()
    {
        var position = Chart(2454228.5).Coordinates[Factors.PersephoneRam];
        Assert.That(Math.Abs(position.Ecliptical[0].MainPosSpeed), Is.LessThan(0.1));
        Assert.That(Math.Abs(position.Equatorial[0].MainPosSpeed), Is.LessThan(0.1));
    }

    /// <summary>The periods must match the ephemeris files: calculable at the limits, not calculable well outside them.</summary>
    [Test]
    public void CalculablePeriod_MatchesTheEphemeris()
    {
        Assert.Multiple(() =>
        {
            foreach (var factor in All.Where(f => f.CalculationType() == CalculationTypes.CommonSe))
            {
                var (start, end) = factor.CalculablePeriod()!.Value;
                foreach (var flags in new[] { 258, 258 + 2048 })
                {
                    Assert.That(Calculates(factor, start, flags), Is.True, $"{factor} start");
                    Assert.That(Calculates(factor, end, flags), Is.True, $"{factor} end");
                }
                if (factor is Factors.NorthNode or Factors.ApogeeMean) continue; // available for a somewhat longer period
                Assert.That(Calculates(factor, start - 1000.0, 258), Is.False, $"{factor} before start");
                Assert.That(Calculates(factor, end + 1000.0, 258), Is.False, $"{factor} after end");
            }
        });
    }

    private static bool Calculates(Factors factor, double jd, int flags)
    {
        try { return SEWrapper.CalculateFactorPosition(jd, factor.SeId(), flags) is not null; }
        catch { return false; }
    }

    [TestCase(-3026600.0)]
    [TestCase(625000.0)]
    [TestCase(640648.0)]
    [TestCase(1757584.5)]
    [TestCase(2816292.0)]
    [TestCase(3419438.0)]
    [TestCase(7857120.0)]
    public void Chart_LeavesOutExactlyTheFactorsOutsideTheirPeriod(double jd)
    {
        var chart = Chart(jd);
        var expected = All.Where(f => !f.IsCalculable(jd)).ToList();
        Assert.That(chart.OmittedFactors ?? [], Is.EquivalentTo(expected));
        Assert.That(chart.Coordinates.Keys.Intersect(expected), Is.Empty);
        Assert.That(All.Except(expected).Except(chart.SkippedFactors ?? []).Except(chart.Coordinates.Keys)
            .Where(f => f.CalculationType() != CalculationTypes.Lots), Is.Empty);
    }

    [Test]
    public void MonthlyEphemeris_KeepsTheOtherFactors()
    {
        var rows = MonthlyEphemerisCalculator.Calculate(100, 1, [Factors.Sun, Factors.Chiron, Factors.Eris],
            Ayanamshas.Tropical, ObserverPositions.Geocentric);
        Assert.That(rows, Has.Count.EqualTo(31));
        Assert.That(rows[0].Positions.Keys, Is.EquivalentTo(new[] { Factors.Sun, Factors.Eris }));
    }

    [Test]
    public void Cycles_StartAtTheCalculablePeriod()
    {
        var series = PeriodCalculator.PerformCalculation(new PeriodCalculatorRequest(Factors.Chiron, 1.0,
            1967600.0, 1967605.0, Coordinates.Longitude, Ayanamshas.Tropical));
        Assert.That(series.Select(p => p.JulianDay), Is.EqualTo(new[] { 1967602.0, 1967603.0, 1967604.0, 1967605.0 }));
    }
}
