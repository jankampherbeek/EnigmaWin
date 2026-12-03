// RadixOverviewModel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Linq;
using System.Threading.Tasks;
using EnigmaWin.Sources.Data.Horoscope;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Shared.Conversion;

namespace EnigmaWin.Sources.Features.Radix.RadixOverview.UI;

internal static class RadixOverviewModel
{
    internal static string FormattedJulianDay(double julianDay)
        => DecimalFormat.Fixed(julianDay, 4);

    /// <summary>True when the session chart is stored in the database.</summary>
    internal static async Task<bool> IsStoredAsync(NamedChart named, IHoroscopeRepository repository)
        => named.HoroscopeId is { } id && await repository.FetchAsync(id) is not null;

    /// <summary>Stores a horoscope that was calculated but not saved, together with its preferred date/time.</summary>
    internal static async Task SaveAsync(HoroscopeSaveData data, IHoroscopeRepository repository)
    {
        await repository.AddAsync(data.Horoscope);
        await repository.AddDateTimeAsync(data.Horoscope.Id, data.DateTime);
    }

    /// <summary>
    /// Finds the stored horoscope a session chart was calculated from.
    /// Uses the stored horoscope id when known; otherwise matches on name and Julian Day.
    /// </summary>
    internal static async Task<Domain.Horoscope?> FindStoredHoroscopeAsync(NamedChart named, IHoroscopeRepository repository)
    {
        if (named.HoroscopeId is { } id && await repository.FetchAsync(id) is { } horoscope)
            return horoscope;

        var julianDay = named.Chart.JulianDay;
        var all = await repository.FetchAllAsync();
        return all.FirstOrDefault(h => h.Name == named.Name
                                       && h.DateTimes.Any(dt => Math.Abs(dt.JulianDate - julianDay) < 1e-6));
    }
}
