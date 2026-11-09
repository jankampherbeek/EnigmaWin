// StartupChartBuilder.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Linq;
using System.Threading.Tasks;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWin.Sources.Features.Synastry;
using Serilog;

namespace EnigmaWin.Sources.Features.Shared;

/// <summary>Where the location of the startup chart came from.</summary>
public enum StartupLocationSource
{
    CurrentLocation,
    HomeLocation,
    None
}

/// <summary>
/// Calculates a chart for the current moment and adds it to IChartSession without persisting it to the database.
/// The location is, in order of preference: the current location of the device, the home location from the
/// active configuration, 0° / 0°. The time is the current moment in UT, so planetary positions do not depend
/// on the timezone.
/// </summary>
public sealed class StartupChartBuilder
{
    private readonly ILocationProvider _locationProvider;
    private readonly Func<DateTime> _utcNow;
    private bool _isBuilding;

    /// <summary>Source of the location used for the last startup chart; null when no chart was built yet.</summary>
    public StartupLocationSource? LastLocationSource { get; private set; }

    public StartupChartBuilder(ILocationProvider locationProvider)
        : this(locationProvider, () => DateTime.UtcNow) { }

    public StartupChartBuilder(ILocationProvider locationProvider, Func<DateTime> utcNow)
    {
        _locationProvider = locationProvider;
        _utcNow = utcNow;
    }

    /// <summary>
    /// Adds the startup chart when the session is still empty. Returns true when a chart was added.
    /// Safe to call more than once: only one startup chart is added, and none when the user already
    /// added a chart while the location was being determined.
    /// </summary>
    public async Task<bool> AddIfNeededAsync(IChartSession chartSession, IConfigContext configContext, IRosetta rosetta)
    {
        if (chartSession.Charts.Count > 0 || _isBuilding) return false;
        _isBuilding = true;
        try
        {
            var current = await _locationProvider.FetchCurrentLocationAsync();
            if (chartSession.Charts.Count > 0) return false;

            var config = configContext.ActiveConfig;
            var calcConfig = config.CalculationConfig;
            var (latitude, longitude, source) = ResolveLocation(current, calcConfig);

            var utcNow = _utcNow();
            var date = new AstronomicalDate(utcNow.Year, utcNow.Month, utcNow.Day);
            var time = new AstronomicalTime(utcNow.Hour, utcNow.Minute, utcNow.Second);

            var factorsToUse = config.FactorConfig.Settings
                .Where(s => s.IsUsed)
                .Select(s => s.Factor)
                .ToList();

            var request = new CalcRequest(
                julianDay: SEWrapper.JulianDay(date, time),
                factorsToUse: factorsToUse,
                houseSystem: calcConfig.HouseSystem.SeId(),
                seFlags: 258,
                latitude: latitude,
                longitude: longitude,
                height: 0.0,
                configData: calcConfig);

            var chart = AstronCalcOrchestrator.PerformCalculation(request);
            var name = rosetta.GetText(RbFile.Localizable, "startup.chart.name");
            chartSession.Add(name, chart, latitude, longitude, 0.0);
            LastLocationSource = source;
            return true;
        }
        finally
        {
            _isBuilding = false;
        }
    }

    /// <summary>Chooses the location for the startup chart. A home location of exactly 0° / 0° counts as not set.</summary>
    public static (double Latitude, double Longitude, StartupLocationSource Source) ResolveLocation(
        GeoLocation? current, CalculationConfig calcConfig)
    {
        if (current is { } location)
            return (location.Latitude, location.Longitude, StartupLocationSource.CurrentLocation);

        if (calcConfig.HomeLatitude != 0.0 || calcConfig.HomeLongitude != 0.0)
        {
            Log.Information("Startup chart: no current location available, using the home location from the configuration");
            return (calcConfig.HomeLatitude, calcConfig.HomeLongitude, StartupLocationSource.HomeLocation);
        }

        Log.Warning("Startup chart: no current location and no home location available, using 0° latitude / 0° longitude");
        return (0.0, 0.0, StartupLocationSource.None);
    }
}
