// ConcurrentCalculationTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Periods.LongTimeEphemeris;
using EnigmaWin.Sources.Features.Periods.MonthlyEphemeris;
using EnigmaWin.Sources.Features.Progressive;
using EnigmaWin.Sources.Features.Progressive.ProgressiveCalendar;
using EnigmaWin.Sources.Features.Progressive.Solar;
using EnigmaWin.Sources.Features.Progressive.TransitSecDir;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.FixStars;
using EnigmaWin.Sources.Features.Synastry;
using EnigmaWintest.TestSupport;

namespace EnigmaWintest.Features.AstronCalc;

/// <summary>The observer position and the ayanamsha are global in the Swiss Ephemeris. Another calculation that changes
/// them at the same time must not influence the results.</summary>
[TestFixture]
[Category(SeTestSetup.Integration)]
public class ConcurrentCalculationTests
{
    private const double Jd = 2455197.5, Latitude = 52.218, Longitude = 6.8956;
    private static readonly int Placidus = HouseSystems.Placidus.SeId();
    private static readonly CalculationConfig Config = CalculationConfig.Default with
    {
        HouseSystem = HouseSystems.Placidus, Ayanamsha = Ayanamshas.Lahiri, ObserverPosition = ObserverPositions.Topocentric
    };

    [SetUp]
    public void SetUp() => SeTestSetup.Initialize();

    private static CalcRequest Request(double jd, params Factors[] factors) =>
        new(jd, factors.ToList(), Placidus, 0, Latitude, Longitude, 0.0, Config);

    private static FullChart Chart(double jd) => AstronCalcOrchestrator.PerformCalculation(
        Request(jd, Factors.Sun, Factors.Moon, Factors.PersephoneRam, Factors.ApogeeDuval));

    /// <summary>Compares the undisturbed result with the results while the observer position and ayanamsha keep changing.</summary>
    private static void ExpectUndisturbed(int repeats, Func<IEnumerable<double>> calculate)
    {
        var expected = calculate().ToList();
        Assert.That(expected, Is.Not.Empty);
        using var stop = new CancellationTokenSource();
        var disturber = Task.Run(() =>
        {
            while (!stop.IsCancellationRequested)
            {
                SEWrapper.SetTopocentric(151.2, -33.9, 0.0);
                SEWrapper.SetAyanamsha(Ayanamshas.Raman.SeId());
            }
        });
        var different = 0;
        try
        {
            for (var i = 0; i < repeats; i++)
                if (!calculate().SequenceEqual(expected)) different++;
        }
        finally
        {
            stop.Cancel();
            disturber.Wait();
        }
        Assert.That(different, Is.Zero, "Number of results that are influenced by another calculation");
    }

    [Test]
    public void FullChart() => ExpectUndisturbed(200, () =>
    {
        var chart = Chart(Jd);
        return chart.Coordinates.OrderBy(c => c.Key)
            .SelectMany(c => new[] { c.Value.Ecliptical[0].MainPos, c.Value.Equatorial[0].MainPos })
            .Append(chart.HousePositions.Ascendant.Longitude)
            .Concat(chart.HousePositions.Cusps.Select(c => c.Longitude));
    });

    [Test]
    public void SingleCoordinate() => ExpectUndisturbed(500, () => new[] { Factors.Moon, Factors.PersephoneRam }
        .Select(f => AstronCalcOrchestrator.PerformSingleCoordinateCalculation(Request(Jd, f), Coordinates.Longitude).Position));

    [Test]
    public void CompositeChart()
    {
        FullChart[] charts = [Chart(Jd), Chart(Jd + 5000.0)];
        ExpectUndisturbed(300, () => CompositeOrchestrator
            .Calculate(charts, Placidus, new CompositeHouseMethod.MidpointsOnly(), Ayanamshas.Lahiri)
            .HousePositions.Cusps.Select(c => c.RightAscension));
    }

    [Test]
    public void SecondaryCusps()
    {
        var radix = Chart(Jd);
        ExpectUndisturbed(300, () => SecondaryCuspsCalculator
            .Calculate(SecondaryCuspMethods.Naibod, radix, Latitude, Longitude, Config, Jd, Jd + 10000.0)!
            .Cusps.Select(c => c.Longitude));
    }

    [Test]
    public void SolarReturn() => ExpectUndisturbed(50, () =>
    {
        var result = SolarReturnOrchestrator.Calculate(Jd, 10, false, -74.0, 40.7, UserConfiguration.Default,
            useParallax: true, birthLon: Longitude, birthLat: Latitude, birthHeight: 0.0);
        return new[] { result.RadixSunLongitude, result.SolarJd };
    });

    [Test]
    public void FixedStar() => ExpectUndisturbed(300, () =>
    {
        var star = FixStarsOrchestrator.GetFixStar("alLeo", Jd, ObserverPositions.Topocentric, Ayanamshas.Lahiri,
            Longitude, Latitude, 0.0)!;
        return new[] { star.Longitude, star.Declination };
    });

    /// <summary>The topocentric position of a star belongs to the location of the chart, not to the last calculated chart.</summary>
    [Test]
    public void TopocentricFixedStar_UsesItsOwnLocation()
    {
        double Star(ObserverPositions observer, double geoLon, double geoLat) => FixStarsOrchestrator
            .GetFixStarSet(["alLeo"], Jd, observer, Ayanamshas.Tropical, geoLon, geoLat, 0.0).Single().Longitude;

        var first     = Star(ObserverPositions.Topocentric, Longitude, Latitude);
        var elsewhere = Star(ObserverPositions.Topocentric, 151.2, -33.9);
        var again     = Star(ObserverPositions.Topocentric, Longitude, Latitude);
        SEWrapper.SetTopocentric(Longitude, Latitude, 0.0);
        var expected  = SEWrapper.CalculateFixStar(Jd, ",alLeo", 2 + 256 + 32768)!.MainPos;
        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(expected));
            Assert.That(again, Is.EqualTo(first));
            Assert.That(elsewhere, Is.Not.EqualTo(first));
            Assert.That(elsewhere, Is.EqualTo(first).Within(1.0 / 3600.0));
            Assert.That(Star(ObserverPositions.Geocentric, Longitude, Latitude),
                Is.EqualTo(Star(ObserverPositions.Geocentric, 151.2, -33.9)));
        });
    }

    [Test]
    public void ProgressiveCalendar()
    {
        var radix = Chart(Jd);
        ExpectUndisturbed(5, () => new ProgressiveCalendarOrchestrator(Jd, radix, LunarNodeTypes.MeanNode,
                new ProgressiveCalendarRadixLocation(Latitude, Longitude, Config))
            .FindEvents(Jd, Jd + 400.0, [new ProgressiveCalendarSelection(ProgressiveCalendarTechnique.Transit, [Factors.Sun])],
                [Factors.Sun], [Aspects.Conjunction, Aspects.Square], 1.0, 1.0, 1.0, new ProgressiveCalendarEventKindToggles())
            .Events.Select(e => e.JulianDay));
    }

    [Test]
    public void MonthlyEphemeris() => ExpectUndisturbed(20, () => MonthlyEphemerisCalculator
        .Calculate(2026, 1, [Factors.Sun, Factors.Moon], Ayanamshas.Lahiri, ObserverPositions.Geocentric)
        .SelectMany(r => r.Positions.Values).Select(p => p.Longitude));

    [Test]
    public void LongTimeEphemeris() => ExpectUndisturbed(300, () => LongTimeEphemerisCalculator
        .CalculateRow(Jd, [Factors.Sun, Factors.Moon], LongTimeEphemerisCoordinate.Longitude,
            Config with { ObserverPosition = ObserverPositions.Geocentric }).Values);
}
