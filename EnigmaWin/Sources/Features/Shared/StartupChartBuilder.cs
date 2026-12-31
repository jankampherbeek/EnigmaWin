// StartupChartBuilder.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Linq;
using System.Threading.Tasks;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Settings;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWin.Sources.Features.Synastry;
using Serilog;

namespace EnigmaWin.Sources.Features.Shared;

/// <summary>Where the location of the startup chart came from.</summary>
public enum StartupLocationSource
{
    CurrentLocation,
    DefaultLocation,
    None
}

/// <summary>
/// Calculates a chart for the current moment and adds it to IChartSession without persisting it to the database.
/// The chart carries the data to store it later from the overview.
/// The location is, in order of preference: the current location of the device, the default location from
/// the settings, 0° / 0°. The time is the current moment in UT, so planetary positions do not depend
/// on the timezone.
/// </summary>
public sealed class StartupChartBuilder
{
    private readonly ILocationProvider _locationProvider;
    private readonly Func<DateTime> _utcNow;
    private readonly Func<DateTime, TimeSpan> _utcOffset;
    private readonly Func<DefaultLocation?> _defaultLocation;
    private bool _isBuilding;

    /// <summary>Source of the location used for the last startup chart; null when no chart was built yet.</summary>
    public StartupLocationSource? LastLocationSource { get; private set; }

    /// <param name="utcOffset">Offset of local time from UT (including daylight saving time) at the given UT moment.</param>
    /// <param name="defaultLocation">Gives the location to use when the current location is not available.</param>
    public StartupChartBuilder(ILocationProvider locationProvider, Func<DateTime>? utcNow = null,
                               Func<DateTime, TimeSpan>? utcOffset = null, Func<DefaultLocation?>? defaultLocation = null)
    {
        _locationProvider = locationProvider;
        _utcNow = utcNow ?? (() => DateTime.UtcNow);
        _utcOffset = utcOffset ?? (moment => TimeZoneInfo.Local.GetUtcOffset(moment));
        _defaultLocation = defaultLocation ?? (() => FileLocations.Current.DefaultLocation);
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
            var defaultLocation = _defaultLocation();
            var (latitude, longitude, source) = ResolveLocation(current, defaultLocation);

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
            // The name of the default location becomes the place name, but only when the default location was used.
            var placeName = source == StartupLocationSource.DefaultLocation && !string.IsNullOrWhiteSpace(defaultLocation?.Name)
                ? defaultLocation.Name.Trim()
                : null;
            var saveData = BuildSaveData(name, latitude, longitude, request.JulianDay, utcNow, _utcOffset(utcNow), placeName);
            chartSession.Add(name, chart, latitude, longitude, 0.0, saveData: saveData,
                             timeZoneOffsetHours: _utcOffset(utcNow).TotalHours);
            LastLocationSource = source;
            return true;
        }
        finally
        {
            _isBuilding = false;
        }
    }

    /// <summary>
    /// The data to store the startup chart later. Date, time and offset use the format of the input screen, with the
    /// local time and the total offset from UT (daylight saving time included), so a stored startup chart can be edited.
    /// </summary>
    public static HoroscopeSaveData BuildSaveData(string name, double latitude, double longitude, double julianDay,
                                                  DateTime utcMoment, TimeSpan utcOffset, string? placeName = null)
    {
        var local = utcMoment + utcOffset;
        var sign = utcOffset < TimeSpan.Zero ? "-" : "+";
        var abs = utcOffset.Duration();
        var offset = $"{sign}{abs.Hours:D2}:{abs.Minutes:D2}:{abs.Seconds:D2}";

        var horoscope = new Horoscope
        {
            Name      = name,
            Category  = "Radix",
            PlaceName = placeName,
            Latitude  = latitude,
            Longitude = longitude
        };
        var dateTime = new HoroscopeDateTime
        {
            HoroscopeId        = horoscope.Id,
            JulianDate         = julianDay,
            TimeZoneIdentifier = offset,
            IsPreferred        = true,
            OriginalInput      = $"{local.Year:D4}-{local.Month:D2}-{local.Day:D2} {local.Hour:D2}:{local.Minute:D2}:{local.Second:D2} {offset}"
        };
        return new HoroscopeSaveData(horoscope, dateTime);
    }

    /// <summary>Chooses the location for the startup chart.</summary>
    public static (double Latitude, double Longitude, StartupLocationSource Source) ResolveLocation(
        GeoLocation? current, DefaultLocation? defaultLocation)
    {
        if (current is { } location)
            return (location.Latitude, location.Longitude, StartupLocationSource.CurrentLocation);

        if (defaultLocation is not null)
        {
            Log.Information("Startup chart: no current location available, using the default location from the settings");
            return (defaultLocation.Latitude, defaultLocation.Longitude, StartupLocationSource.DefaultLocation);
        }

        Log.Warning("Startup chart: no current location and no default location available, using 0° latitude / 0° longitude");
        return (0.0, 0.0, StartupLocationSource.None);
    }
}
