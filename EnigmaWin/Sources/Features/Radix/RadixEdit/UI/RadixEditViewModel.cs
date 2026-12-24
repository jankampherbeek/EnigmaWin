// RadixEditViewModel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using EnigmaWin.Sources.AppShell.Navigation;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Data.Horoscope;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Radix.RadixInput.UI;
using EnigmaWin.Sources.Features.Shared.I18n;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWin.Sources.Features.Radix.RadixEdit.UI;

public sealed partial class RadixEditViewModel : RadixInputViewModel
{
    public new string LabelTitle   => _rosetta.GetText(RbFile.RadixEdit, "view.radixeditscreen.title");
    public     string LabelApply   => _rosetta.GetText(RbFile.RadixEdit, "view.radixeditscreen.apply");
    public new string TooltipHelp  => _rosetta.GetText(RbFile.RadixEdit, "view.radixeditscreen.help.tooltip");
    public new string LabelClose   => _rosetta.GetText(RbFile.RadixEdit, "view.radixeditscreen.help.close");

    public RadixEditViewModel(
        RadixInputModel      model,
        INavigationService   navigationService,
        IChartSession        chartSession,
        IRosetta             rosetta,
        IHoroscopeRepository horoscopeRepository,
        IConfigContext       configContext)
        : base(model, navigationService, chartSession, rosetta, horoscopeRepository, configContext)
    {
        LoadFromSession();
    }

    internal async Task ApplyAsync()
    {
        if (!CanCalculate || !int.TryParse(Year, out var enteredYear)
            || Month is not int month || Day is not int day || Hour is not int hour)
            return;
        var minute = Minute ?? 0;
        var second = Second ?? 0;

        var inputData = new RadixInputModel.InputData(
            ChartName:          ChartName,
            Year:               enteredYear,
            Month:              month,
            Day:                day,
            Calendar:           Calendar.Value,
            YearCount:          YearCount.Value,
            Hour:               hour,
            Minute:             minute,
            Second:             second,
            OffsetHour:         OffsetHour,
            OffsetMinute:       OffsetMinute,
            OffsetSecond:       OffsetSecond,
            OffsetDirection:    OffsetDirection.Value,
            Dst:                Dst.Value,
            LongitudeDegree:    LongitudeDegree,
            LongitudeMinute:    LongitudeMinute,
            LongitudeSecond:    LongitudeSecond,
            LongitudeDirection: LongitudeDirection.Value,
            LatitudeDegree:     LatitudeDegree,
            LatitudeMinute:     LatitudeMinute,
            LatitudeSecond:     LatitudeSecond,
            LatitudeDirection:  LatitudeDirection.Value
        );

        var (chart, request) = new RadixInputModel().CalculateWithRequest(inputData, _configContext.ActiveConfig.FactorConfig, _configContext.ActiveConfig.CalculationConfig);

        var editingHoroscope = _chartSession.EditingHoroscope;
        var horoscopeId = editingHoroscope?.Id;
        if (editingHoroscope is not null)
        {
            var updatedHoroscope = editingHoroscope with
            {
                Name         = ChartName,
                Notes        = string.IsNullOrWhiteSpace(Description) ? null : Description,
                Source       = string.IsNullOrWhiteSpace(Source) ? null : Source,
                RoddenRating = RoddenRating.Value,
                PlaceName    = string.IsNullOrWhiteSpace(LocationName) ? null : LocationName,
                Country      = CountryName,
                Latitude     = request.Latitude,
                Longitude    = request.Longitude
            };

            await _horoscopeRepository.UpdateAsync(updatedHoroscope);

            var preferredDateTime = editingHoroscope.DateTimes.FirstOrDefault(dt => dt.IsPreferred)
                                    ?? editingHoroscope.DateTimes.FirstOrDefault();

            if (preferredDateTime is not null)
            {
                var updatedDateTime = preferredDateTime with
                {
                    JulianDate         = request.JulianDay,
                    TimeZoneIdentifier = RadixInputModel.TimeZoneIdentifier(inputData),
                    OriginalInput      = RadixInputModel.OriginalInput(inputData)
                };
                await _horoscopeRepository.UpdateDateTimeAsync(updatedDateTime);
            }

            _chartSession.EditingHoroscope = null;
        }

        var editingNamedChart = _chartSession.EditingNamedChart;
        if (editingNamedChart is not null)
        {
            _chartSession.Replace(editingNamedChart, ChartName, chart,
                request.Latitude, request.Longitude, request.Height, horoscopeId,
                RadixInputModel.TimeZoneOffsetHours(inputData), inputData.Calendar == CalendarStyle.Gregorian);
            _chartSession.EditingNamedChart = null;
        }
        else if (editingHoroscope is not null)
        {
            // Edited from the search screen while the horoscope was not open in the session: open it now.
            _chartSession.Add(ChartName, chart, request.Latitude, request.Longitude, request.Height, horoscopeId,
                timeZoneOffsetHours: RadixInputModel.TimeZoneOffsetHours(inputData),
                gregorian: inputData.Calendar == CalendarStyle.Gregorian);
        }

        _navigationService.NavigateMain(AppRoutes.RadixOverview);
        _navigationService.NavigateDetail(AppRoutes.RadixChart);
    }

    /// <summary>Leaves the edit screen without saving and returns to the overview.</summary>
    internal void CloseEdit()
    {
        _chartSession.EditingHoroscope  = null;
        _chartSession.EditingNamedChart = null;
        _navigationService.NavigateMain(AppRoutes.RadixOverview);
        _navigationService.NavigateDetail(AppRoutes.RadixChart);
    }

    private void LoadFromSession()
    {
        var horoscope = _chartSession.EditingHoroscope;
        if (horoscope is null) return;

        ChartName    = horoscope.Name;
        Description  = horoscope.Notes  ?? string.Empty;
        Source       = horoscope.Source ?? string.Empty;
        RoddenRating = RoddenRatingValues.FirstOrDefault(v => v.Value == horoscope.RoddenRating)
                       ?? RoddenRatingValues.First();
        LocationName = horoscope.PlaceName ?? string.Empty;
        PrePopulateLocation(horoscope.Country, horoscope.PlaceName);

        if (horoscope.Longitude.HasValue)
        {
            var (deg, min, sec, west) = DecomposeDegrees(horoscope.Longitude.Value);
            LongitudeDegree    = deg;
            LongitudeMinute    = min;
            LongitudeSecond    = sec;
            LongitudeDirection = LongitudeDirectionValues.First(v =>
                v.Value == (west ? LongitudeHemisphere.West : LongitudeHemisphere.East));
        }

        if (horoscope.Latitude.HasValue)
        {
            var (deg, min, sec, south) = DecomposeDegrees(horoscope.Latitude.Value);
            LatitudeDegree    = deg;
            LatitudeMinute    = min;
            LatitudeSecond    = sec;
            LatitudeDirection = LatitudeDirectionValues.First(v =>
                v.Value == (south ? LatitudeHemisphere.South : LatitudeHemisphere.North));
        }

        var preferredDateTime = horoscope.DateTimes.FirstOrDefault(dt => dt.IsPreferred)
                                ?? horoscope.DateTimes.FirstOrDefault();

        if (preferredDateTime is null) return;
        var jd = preferredDateTime.JulianDate;
        if (preferredDateTime.OriginalInput is not { } input ||
            (!ParseOriginalInput(input) && !ParseLegacyInput(input, jd)))
            ApplyFromJulianDay(jd);
    }

    private static readonly Regex LegacyInputPattern = new(
        @"^\[(\w{3})\]\s*(-?\d+),\s*(\d{1,2})\s*\[([gj])\]\s*(\d{1,2}):(\d{2}):(\d{2})\s*\[([+-]?[\d.]+)\s*([^\]]*)\]",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly string[] LegacyMonths =
        ["jan", "feb", "mar", "apr", "may", "jun", "jul", "aug", "sep", "oct", "nov", "dec"];

    /// <summary>
    /// Parses the original input in the legacy format of older Enigma versions,
    /// e.g. "[jun] 1953, 22 [g] 01:30:00 [1 No DST]": month, year, day, calendar (g/j), time, offset in hours and DST.
    /// The offset is derived from the Julian Day (local Julian Day minus UT Julian Day, rounded to whole minutes,
    /// DST taken off), the same way as EnigmaApl does. Returns false, without changing any field, when not readable.
    /// </summary>
    private bool ParseLegacyInput(string originalInput, double julianDay)
    {
        var match = LegacyInputPattern.Match(originalInput.Trim());
        if (!match.Success) return false;
        var monthIndex = Array.IndexOf(LegacyMonths, match.Groups[1].Value.ToLowerInvariant());
        if (monthIndex < 0 ||
            !int.TryParse(match.Groups[2].Value, out var year) ||
            !int.TryParse(match.Groups[3].Value, out var day) ||
            !int.TryParse(match.Groups[5].Value, out var hour) ||
            !int.TryParse(match.Groups[6].Value, out var minute) ||
            !int.TryParse(match.Groups[7].Value, out var second))
            return false;

        var gregorian = !match.Groups[4].Value.Equals("j", StringComparison.OrdinalIgnoreCase);
        var dstText   = match.Groups[9].Value.ToLowerInvariant();
        var dst       = dstText.Contains("dst") && !dstText.Contains("no");

        var localJd       = SEWrapper.JulianDay(new AstronomicalDate(year, monthIndex + 1, day, gregorian),
                                                new AstronomicalTime(hour, minute, second));
        var totalMinutes  = (int)Math.Round((localJd - julianDay) * 24.0 * 60.0);
        var standardMin   = totalMinutes - (dst ? 60 : 0);

        YearCount       = YearCountValues.First(v => v.Value == (year > 0 ? Domain.YearCount.CE : Domain.YearCount.Astronomical));
        Year            = year.ToString();
        Month           = monthIndex + 1;
        Day             = day;
        Hour            = hour;
        Minute          = minute;
        Second          = second;
        OffsetHour      = Math.Abs(standardMin) / 60;
        OffsetMinute    = Math.Abs(standardMin) % 60;
        OffsetSecond    = 0;
        OffsetDirection = OffsetDirectionValues.First(v => v.Value == (standardMin >= 0 ? UTOffsetDirection.Later : UTOffsetDirection.Earlier));
        Dst             = DstValues.First(v => v.Value == (dst ? DSTOption.DST : DSTOption.NoDST));
        Calendar        = CalendarValues.First(v => v.Value == (gregorian ? CalendarStyle.Gregorian : CalendarStyle.Julian));
        return true;
    }

    /// <summary>
    /// Fallback for an original input that cannot be read (for instance from an older Enigma version):
    /// date and time from the Julian Day as UT, offset 0, without DST, Gregorian calendar.
    /// Without this fallback the fields would keep their defaults, and applying would overwrite the birth moment.
    /// </summary>
    private void ApplyFromJulianDay(double julianDay)
    {
        var dt = SEWrapper.DateFromJulianDay(julianDay, true);
        YearCount       = YearCountValues.First(v => v.Value == (dt.Date.Year > 0 ? Domain.YearCount.CE : Domain.YearCount.Astronomical));
        Year            = dt.Date.Year.ToString();
        Month           = dt.Date.Month;
        Day             = dt.Date.Day;
        Hour            = dt.Time.Hour;
        Minute          = dt.Time.Minute;
        Second          = dt.Time.Second;
        OffsetHour      = 0;
        OffsetMinute    = 0;
        OffsetSecond    = 0;
        OffsetDirection = OffsetDirectionValues.First(v => v.Value == UTOffsetDirection.Later);
        Dst             = DstValues.First(v => v.Value == DSTOption.NoDST);
        Calendar        = CalendarValues.First(v => v.Value == CalendarStyle.Gregorian);
    }

    /// <summary>
    /// Parses the original input: "yyyy-mm-dd hh:mm:ss +hh:mm:ss[ DST][ Greg.|Jul.]".
    /// Older entries have no DST and calendar marks: they are read as without DST, Gregorian calendar.
    /// Returns false, without changing any field, when date, time or offset cannot be read.
    /// </summary>
    private bool ParseOriginalInput(string originalInput)
    {
        var parts = originalInput.Split(' ');
        if (parts.Length < 3) return false;
        if (!IsReadable(parts)) return false;

        var marks = parts.Skip(3).ToList();
        Dst      = DstValues.First(v => v.Value == (marks.Contains("DST") ? DSTOption.DST : DSTOption.NoDST));
        Calendar = CalendarValues.First(v => v.Value == (marks.Contains("Jul.") ? CalendarStyle.Julian : CalendarStyle.Gregorian));

        var dateParts = parts[0].Split('-');
        var timeParts = parts[1].Split(':');
        var offsetStr = parts[2];

        if (dateParts.Length == 3 &&
            int.TryParse(dateParts[0], out var year) &&
            int.TryParse(dateParts[1], out var month) &&
            int.TryParse(dateParts[2], out var day))
        {
            Year  = year.ToString();
            Month = month;
            Day   = day;
        }

        if (timeParts.Length == 3 &&
            int.TryParse(timeParts[0], out var hour) &&
            int.TryParse(timeParts[1], out var minute) &&
            int.TryParse(timeParts[2], out var second))
        {
            Hour   = hour;
            Minute = minute;
            Second = second;
        }

        if (offsetStr.Length >= 1)
        {
            var sign       = offsetStr[0];
            var offsetDir  = sign == '-' ? UTOffsetDirection.Earlier : UTOffsetDirection.Later;
            OffsetDirection = OffsetDirectionValues.First(v => v.Value == offsetDir);

            var offsetParts = offsetStr.Substring(1).Split(':');
            if (offsetParts.Length == 3 &&
                int.TryParse(offsetParts[0], out var oh) &&
                int.TryParse(offsetParts[1], out var om) &&
                int.TryParse(offsetParts[2], out var os))
            {
                OffsetHour   = oh;
                OffsetMinute = om;
                OffsetSecond = os;
            }
        }
        return true;
    }

    /// <summary>True when the date, time and offset parts of the original input can all be read.</summary>
    private static bool IsReadable(string[] parts)
    {
        var dateParts   = parts[0].Split('-');
        var timeParts   = parts[1].Split(':');
        var offsetStr   = parts[2];
        var offsetParts = offsetStr.Length > 1 ? offsetStr.Substring(1).Split(':') : [];
        return dateParts.Length == 3 && dateParts.All(p => int.TryParse(p, out _)) &&
               timeParts.Length == 3 && timeParts.All(p => int.TryParse(p, out _)) &&
               (offsetStr.StartsWith('+') || offsetStr.StartsWith('-')) &&
               offsetParts.Length == 3 && offsetParts.All(p => int.TryParse(p, out _));
    }

    private static (int deg, int min, int sec, bool negative) DecomposeDegrees(double value)
    {
        var negative = value < 0;
        var abs      = Math.Abs(value);
        var deg      = (int)abs;
        var minRaw   = (abs - deg) * 60.0;
        var min      = (int)minRaw;
        var sec      = (int)Math.Round((minRaw - min) * 60.0);
        if (sec == 60) { sec = 0; min++; }
        if (min == 60) { min = 0; deg++; }
        return (deg, min, sec, negative);
    }
}
