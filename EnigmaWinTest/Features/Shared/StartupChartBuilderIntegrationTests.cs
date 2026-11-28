// StartupChartBuilderIntegrationTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Linq;
using System.Threading.Tasks;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Shared;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWin.Sources.Features.Synastry;
using EnigmaWintest.TestSupport;

namespace EnigmaWintest.Features.Shared;

/// <summary>
/// Integration tests for the startup chart: real Swiss Ephemeris calculation and a real ChartSession,
/// with a fake location provider and a fixed moment.
/// </summary>
[TestFixture]
[Category(SeTestSetup.Integration)]
public class StartupChartBuilderIntegrationTests
{
    private static readonly GeoLocation Enschede = new(52.218055, 6.895555);
    private const double ParisLat = 48.856667, ParisLon = 2.351667;
    private const double Tolerance = 1e-9;

    // 2026-01-29 08:37:30 UT; Julian Day = 2461069.5 + 8.625 / 24.
    private static readonly DateTime WinterMoment = new(2026, 1, 29, 8, 37, 30, DateTimeKind.Utc);
    private const double WinterJulianDay = 2461069.859375;

    [SetUp]
    public void SetUp() => SeTestSetup.Initialize();

    private static (StartupChartBuilder Builder, FakeLocationProvider Provider) MakeBuilder(
        GeoLocation? location, TimeSpan delay = default)
    {
        var provider = new FakeLocationProvider(location, delay);
        return (new StartupChartBuilder(provider, () => WinterMoment), provider);
    }

    private static ConfigContext MakeConfigContext(double homeLat = 0.0, double homeLon = 0.0, string homeName = "")
    {
        var config = UserConfiguration.Default;
        config.CalculationConfig = config.CalculationConfig with
        {
            HomeLatitude = homeLat, HomeLongitude = homeLon, HomeLocationName = homeName
        };
        return new ConfigContext { ActiveConfig = config };
    }

    // ── Location ─────────────────────────────────────────────────────────────

    [Test]
    public async Task UsesCurrentLocationWhenAvailable()
    {
        var (builder, _) = MakeBuilder(Enschede);
        var session = new ChartSession();

        var added = await builder.AddIfNeededAsync(session, MakeConfigContext(ParisLat, ParisLon), new FakeRosetta());

        Assert.Multiple(() =>
        {
            Assert.That(added, Is.True);
            Assert.That(session.Selected!.Latitude, Is.EqualTo(Enschede.Latitude).Within(Tolerance));
            Assert.That(session.Selected!.Longitude, Is.EqualTo(Enschede.Longitude).Within(Tolerance));
            Assert.That(builder.LastLocationSource, Is.EqualTo(StartupLocationSource.CurrentLocation));
        });
    }

    [Test]
    public async Task UsesHomeLocationWhenCurrentLocationIsNotAvailable()
    {
        var (builder, _) = MakeBuilder(null);
        var session = new ChartSession();

        await builder.AddIfNeededAsync(session, MakeConfigContext(ParisLat, ParisLon), new FakeRosetta());

        Assert.Multiple(() =>
        {
            Assert.That(session.Selected!.Latitude, Is.EqualTo(ParisLat).Within(Tolerance));
            Assert.That(session.Selected!.Longitude, Is.EqualTo(ParisLon).Within(Tolerance));
            Assert.That(builder.LastLocationSource, Is.EqualTo(StartupLocationSource.HomeLocation));
        });
    }

    [Test]
    public async Task UsesHomeLocationNameAsPlaceNameOnlyWhenHomeLocationIsUsed()
    {
        var (homeBuilder, _) = MakeBuilder(null);
        var homeSession = new ChartSession();
        await homeBuilder.AddIfNeededAsync(homeSession, MakeConfigContext(ParisLat, ParisLon, "Paris"), new FakeRosetta());

        var (currentBuilder, _) = MakeBuilder(Enschede);
        var currentSession = new ChartSession();
        await currentBuilder.AddIfNeededAsync(currentSession, MakeConfigContext(ParisLat, ParisLon, "Paris"), new FakeRosetta());

        Assert.Multiple(() =>
        {
            Assert.That(homeSession.Selected!.HoroscopeId, Is.Null);
            Assert.That(homeSession.Selected!.SaveData!.Horoscope.PlaceName, Is.EqualTo("Paris"));
            Assert.That(currentSession.Selected!.SaveData!.Horoscope.PlaceName, Is.Null);
        });
    }

    [Test]
    public async Task UsesZeroZeroWhenNoLocationIsAvailable()
    {
        var (builder, _) = MakeBuilder(null);
        var session = new ChartSession();

        await builder.AddIfNeededAsync(session, MakeConfigContext(), new FakeRosetta());

        Assert.Multiple(() =>
        {
            Assert.That(session.Selected!.Latitude, Is.EqualTo(0.0));
            Assert.That(session.Selected!.Longitude, Is.EqualTo(0.0));
            Assert.That(builder.LastLocationSource, Is.EqualTo(StartupLocationSource.None));
        });
    }

    // ── Moment ───────────────────────────────────────────────────────────────

    [Test]
    public async Task CalculatesForTheGivenMomentInUT()
    {
        var (builder, _) = MakeBuilder(Enschede);
        var session = new ChartSession();

        await builder.AddIfNeededAsync(session, MakeConfigContext(), new FakeRosetta());

        Assert.That(session.SelectedChart!.JulianDay, Is.EqualTo(WinterJulianDay).Within(1e-6));
    }

    // ── Only one startup chart ───────────────────────────────────────────────

    [Test]
    public async Task AddsOnlyOneChartWhenStartedTwiceConcurrently()
    {
        var (builder, provider) = MakeBuilder(Enschede, TimeSpan.FromMilliseconds(50));
        var session = new ChartSession();
        var configContext = MakeConfigContext();

        var results = await Task.WhenAll(
            builder.AddIfNeededAsync(session, configContext, new FakeRosetta()),
            builder.AddIfNeededAsync(session, configContext, new FakeRosetta()));

        Assert.Multiple(() =>
        {
            Assert.That(results.Count(r => r), Is.EqualTo(1));
            Assert.That(session.Charts, Has.Count.EqualTo(1));
            Assert.That(provider.RequestCount, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task DoesNothingWhenTheSessionAlreadyHasCharts()
    {
        var (builder, provider) = MakeBuilder(Enschede);
        var session = new ChartSession();
        var configContext = MakeConfigContext();
        await builder.AddIfNeededAsync(session, configContext, new FakeRosetta());

        var addedAgain = await builder.AddIfNeededAsync(session, configContext, new FakeRosetta());

        Assert.Multiple(() =>
        {
            Assert.That(addedAgain, Is.False);
            Assert.That(session.Charts, Has.Count.EqualTo(1));
            Assert.That(provider.RequestCount, Is.EqualTo(1));
        });
    }

    private sealed class FakeRosetta : IRosetta
    {
        public void SetLanguage(string language) { }
        public string GetLanguage() => "en";
        public string GetText(RbFile file, string key) => key;
    }
}
