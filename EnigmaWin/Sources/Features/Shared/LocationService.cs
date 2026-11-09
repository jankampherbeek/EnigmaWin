// LocationService.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Threading.Tasks;
using EnigmaWin.Sources.Features.Synastry;
using Serilog;
using Windows.Devices.Geolocation;

namespace EnigmaWin.Sources.Features.Shared;

/// <summary>Provides the current location of the device; null when it is not available.</summary>
public interface ILocationProvider
{
    Task<GeoLocation?> FetchCurrentLocationAsync();
}

/// <summary>
/// Fetches the current location once via the Windows location service. Resolves to null when access is
/// denied (Windows privacy settings), when the lookup fails, or when no location is received within the timeout.
/// Callers that arrive while a lookup is running share that lookup, so every caller gets an answer.
/// </summary>
public sealed class LocationService : ILocationProvider
{
    /// <summary>Maximum time to wait for a location, including the time the user needs to answer a permission prompt.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    /// <summary>A position that Windows already has and that is younger than this is used without a new lookup.</summary>
    private static readonly TimeSpan MaximumAge = TimeSpan.FromHours(1);

    private readonly object _lock = new();
    private Task<GeoLocation?>? _pending;

    public Task<GeoLocation?> FetchCurrentLocationAsync()
    {
        lock (_lock)
        {
            if (_pending is { IsCompleted: false })
                return _pending;
            _pending = FetchWithTimeoutAsync();
            return _pending;
        }
    }

    private static async Task<GeoLocation?> FetchWithTimeoutAsync()
    {
        var lookup = LookupAsync();
        var winner = await Task.WhenAny(lookup, Task.Delay(Timeout)).ConfigureAwait(false);
        if (winner == lookup)
            return await lookup.ConfigureAwait(false);

        Log.Warning("LocationService: no location received within {Seconds} seconds", Timeout.TotalSeconds);
        return null;
    }

    /// <summary>Never throws: every failure is logged and results in null.</summary>
    private static async Task<GeoLocation?> LookupAsync()
    {
        try
        {
            var access = await Geolocator.RequestAccessAsync();
            if (access != GeolocationAccessStatus.Allowed)
            {
                Log.Warning("LocationService: location access not allowed (status {Status})", access);
                return null;
            }

            var locator = new Geolocator { DesiredAccuracyInMeters = 3000 };
            var position = await locator.GetGeopositionAsync(MaximumAge, Timeout);
            var point = position.Coordinate.Point.Position;
            return new GeoLocation(point.Latitude, point.Longitude);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "LocationService: failed to get location");
            return null;
        }
    }
}
