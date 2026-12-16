// StartupChartBuilderTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Shared;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWin.Sources.Features.Synastry;

namespace EnigmaWintest.Features.Shared;

/// <summary>Tests for the location choice and the guards of StartupChartBuilder (no Swiss Ephemeris needed).</summary>
[TestFixture]
public class StartupChartBuilderTests
{
    private static CalculationConfig CalcConfig(double homeLat, double homeLon) =>
        CalculationConfig.Default with { HomeLatitude = homeLat, HomeLongitude = homeLon };

    [Test]
    public void ResolveLocation_UsesCurrentLocationWhenAvailable()
    {
        var (lat, lon, source) = StartupChartBuilder.ResolveLocation(new GeoLocation(52.2, 6.9), CalcConfig(48.8, 2.3));
        Assert.Multiple(() =>
        {
            Assert.That(lat, Is.EqualTo(52.2));
            Assert.That(lon, Is.EqualTo(6.9));
            Assert.That(source, Is.EqualTo(StartupLocationSource.CurrentLocation));
        });
    }

    [Test]
    public void ResolveLocation_FallsBackToHomeLocation()
    {
        var (lat, lon, source) = StartupChartBuilder.ResolveLocation(null, CalcConfig(48.8, 2.3));
        Assert.Multiple(() =>
        {
            Assert.That(lat, Is.EqualTo(48.8));
            Assert.That(lon, Is.EqualTo(2.3));
            Assert.That(source, Is.EqualTo(StartupLocationSource.HomeLocation));
        });
    }

    [Test]
    public void ResolveLocation_HomeLocationOnlyLongitudeSet_IsUsed()
    {
        var (_, lon, source) = StartupChartBuilder.ResolveLocation(null, CalcConfig(0.0, -75.0));
        Assert.Multiple(() =>
        {
            Assert.That(lon, Is.EqualTo(-75.0));
            Assert.That(source, Is.EqualTo(StartupLocationSource.HomeLocation));
        });
    }

    [Test]
    public void ResolveLocation_NoLocationAtAll_UsesZeroZero()
    {
        var (lat, lon, source) = StartupChartBuilder.ResolveLocation(null, CalcConfig(0.0, 0.0));
        Assert.Multiple(() =>
        {
            Assert.That(lat, Is.EqualTo(0.0));
            Assert.That(lon, Is.EqualTo(0.0));
            Assert.That(source, Is.EqualTo(StartupLocationSource.None));
        });
    }

    [Test]
    public async Task AddIfNeeded_SessionNotEmpty_DoesNotLookUpLocation()
    {
        var provider = new FakeLocationProvider();
        var session = new FakeChartSession();
        session.AddExistingChart();
        var builder = new StartupChartBuilder(provider);

        var added = await builder.AddIfNeededAsync(session, new ConfigContext(), new FakeRosetta());

        Assert.Multiple(() =>
        {
            Assert.That(added, Is.False);
            Assert.That(provider.CallCount, Is.EqualTo(0));
            Assert.That(builder.LastLocationSource, Is.Null);
        });
    }

    [Test]
    public async Task AddIfNeeded_SecondCallWhileLookingUp_ReturnsFalse_AndUserChartWins()
    {
        var provider = new FakeLocationProvider();
        var session = new FakeChartSession();
        var builder = new StartupChartBuilder(provider);

        var first = builder.AddIfNeededAsync(session, new ConfigContext(), new FakeRosetta());
        var second = await builder.AddIfNeededAsync(session, new ConfigContext(), new FakeRosetta());

        // The user adds a chart while the location is still being determined.
        session.AddExistingChart();
        provider.Complete(new GeoLocation(52.2, 6.9));
        var firstResult = await first;

        Assert.Multiple(() =>
        {
            Assert.That(second, Is.False);
            Assert.That(firstResult, Is.False);
            Assert.That(provider.CallCount, Is.EqualTo(1));
            Assert.That(session.Charts, Has.Count.EqualTo(1));
        });
    }

    private sealed class FakeLocationProvider : ILocationProvider
    {
        private readonly TaskCompletionSource<GeoLocation?> _tcs = new();
        public int CallCount { get; private set; }

        public Task<GeoLocation?> FetchCurrentLocationAsync()
        {
            CallCount++;
            return _tcs.Task;
        }

        public void Complete(GeoLocation? location) => _tcs.SetResult(location);
    }

    [Test]
    public void BuildSaveData_UsesLocalTimeAndTotalOffset()
    {
        var utc = new System.DateTime(2026, 7, 15, 12, 0, 0, System.DateTimeKind.Utc);
        var data = StartupChartBuilder.BuildSaveData("Now", 52.2, 6.9, 2461237.0, utc, System.TimeSpan.FromHours(2));
        Assert.Multiple(() =>
        {
            Assert.That(data.Horoscope.Name, Is.EqualTo("Now"));
            Assert.That(data.Horoscope.Latitude, Is.EqualTo(52.2));
            Assert.That(data.Horoscope.Longitude, Is.EqualTo(6.9));
            Assert.That(data.DateTime.HoroscopeId, Is.EqualTo(data.Horoscope.Id));
            Assert.That(data.DateTime.JulianDate, Is.EqualTo(2461237.0));
            Assert.That(data.DateTime.IsPreferred, Is.True);
            Assert.That(data.DateTime.TimeZoneIdentifier, Is.EqualTo("+02:00:00"));
            Assert.That(data.DateTime.OriginalInput, Is.EqualTo("2026-07-15 14:00:00 +02:00:00"));
        });
    }

    [Test]
    public void BuildSaveData_UsesThePlaceName()
    {
        var utc = new System.DateTime(2026, 7, 15, 12, 0, 0, System.DateTimeKind.Utc);
        var withName = StartupChartBuilder.BuildSaveData("Now", 52.2, 6.9, 2461237.0, utc, System.TimeSpan.Zero, "Enschede");
        var withoutName = StartupChartBuilder.BuildSaveData("Now", 52.2, 6.9, 2461237.0, utc, System.TimeSpan.Zero);
        Assert.Multiple(() =>
        {
            Assert.That(withName.Horoscope.PlaceName, Is.EqualTo("Enschede"));
            Assert.That(withoutName.Horoscope.PlaceName, Is.Null);
        });
    }

    [Test]
    public void BuildSaveData_NegativeOffset()
    {
        var utc = new System.DateTime(2026, 1, 1, 3, 0, 0, System.DateTimeKind.Utc);
        var data = StartupChartBuilder.BuildSaveData("Now", 40.7, -74.0, 2461041.625, utc, System.TimeSpan.FromHours(-5.5));
        Assert.That(data.DateTime.OriginalInput, Is.EqualTo("2025-12-31 21:30:00 -05:30:00"));
    }

    private sealed class FakeRosetta : IRosetta
    {
        public void SetLanguage(string language) { }
        public string GetLanguage() => "en";
        public string GetText(RbFile file, string key) => key;
    }

    private sealed class FakeChartSession : IChartSession
    {
        private readonly List<NamedChart> _charts = [];
        public event PropertyChangedEventHandler? PropertyChanged;
        public IReadOnlyList<NamedChart> Charts => _charts;
        public NamedChart? Selected => null;
        public FullChart? SelectedChart => null;
        public Horoscope? EditingHoroscope { get; set; }
        public NamedChart? EditingNamedChart { get; set; }

        public void AddExistingChart() =>
            _charts.Add(new NamedChart(System.Guid.NewGuid(), "User chart", null!, 0.0, 0.0, 0.0));

        public void Add(string name, FullChart chart, double latitude, double longitude, double height, System.Guid? horoscopeId = null,
                        HoroscopeSaveData? saveData = null, double timeZoneOffsetHours = 0.0, bool gregorian = true) =>
            _charts.Add(new NamedChart(System.Guid.NewGuid(), name, chart, latitude, longitude, height, horoscopeId, saveData,
                                       timeZoneOffsetHours, gregorian));

        public void Select(NamedChart namedChart) { }
        public void Replace(NamedChart old, string newName, FullChart newChart, double latitude, double longitude, double height,
                            System.Guid? horoscopeId = null, double? timeZoneOffsetHours = null,
                            bool? gregorian = null) { }
        public void Remove(NamedChart namedChart) => _charts.Remove(namedChart);
        public void RemoveByName(string name) => _charts.RemoveAll(c => c.Name == name);
        public void MarkStored(NamedChart namedChart, System.Guid horoscopeId) { }
        public void Clear() => _charts.Clear();
        public void RecalculateAll(IReadOnlyList<Factors> factorsToUse, CalculationConfig calculationConfig) { }
    }
}
