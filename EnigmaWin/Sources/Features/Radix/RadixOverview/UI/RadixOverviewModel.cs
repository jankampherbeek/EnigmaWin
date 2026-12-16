// RadixOverviewModel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Linq;
using System.Threading.Tasks;
using EnigmaWin.Sources.Data.Horoscope;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;

namespace EnigmaWin.Sources.Features.Radix.RadixOverview.UI;

internal static class RadixOverviewModel
{
    /// <summary>
    /// Formats the local date and time of a session chart as "yyyy/mm/dd hh:mm:ss G" (Gregorian calendar) or
    /// "... J" (Julian calendar): the UT Julian Day corrected with the chart's offset from UT (daylight saving
    /// time included), rounded to whole seconds.
    /// </summary>
    internal static string FormattedDateTime(NamedChart named)
    {
        var localJulianDay = Math.Round((named.Chart.JulianDay + named.TimeZoneOffsetHours / 24.0) * 86400.0) / 86400.0;
        var dateTime = SEWrapper.DateFromJulianDay(localJulianDay, named.Gregorian);
        var date = dateTime.Date;
        var totalSeconds = Math.Min((int)Math.Round(dateTime.Time.HourDecimal * 3600.0), 86399);
        var calendar = named.Gregorian ? "G" : "J";
        return $"{date.Year:D4}/{date.Month:D2}/{date.Day:D2} " +
               $"{totalSeconds / 3600:D2}:{totalSeconds % 3600 / 60:D2}:{totalSeconds % 60:D2} {calendar}";
    }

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
