// FakeLocationProvider.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Threading;
using System.Threading.Tasks;
using EnigmaWin.Sources.Features.Shared;
using EnigmaWin.Sources.Features.Synastry;

namespace EnigmaWintest.TestSupport;

/// <summary>Location provider with a fixed answer and an optional delay; counts the requests.</summary>
public sealed class FakeLocationProvider(GeoLocation? location, TimeSpan delay = default) : ILocationProvider
{
    private int _requestCount;

    public int RequestCount => _requestCount;

    public async Task<GeoLocation?> FetchCurrentLocationAsync()
    {
        Interlocked.Increment(ref _requestCount);
        if (delay > TimeSpan.Zero) await Task.Delay(delay);
        return location;
    }
}
