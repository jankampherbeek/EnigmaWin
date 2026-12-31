// RadixSearchModel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Features.Shared.Conversion;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EnigmaWin.Sources.Data.Horoscope;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWin.Sources.Features.Radix.RadixSearch.UI;

public sealed record HoroscopeSearchRow(
    Guid   HoroscopeId,
    string Name,
    string DisplayDateTime,
    string DisplayLocation,
    double Latitude,
    double Longitude,
    double JulianDate,
    double TimeZoneOffsetHours,
    bool   Gregorian,
    string LabelSelect,
    string LabelEdit,
    string LabelDelete);

public static class RadixSearchModel
{
    public static async Task<IReadOnlyList<HoroscopeSearchRow>> SearchAsync(
        string nameFragment,
        IHoroscopeRepository repository,
        IRosetta rosetta)
    {
        var all = await repository.FetchAllAsync();

        var matches = string.IsNullOrWhiteSpace(nameFragment)
            ? all
            : all.Where(h => h.Name.Contains(nameFragment, StringComparison.OrdinalIgnoreCase));

        var labelSelect = rosetta.GetText(RbFile.RadixSearch, "view.radixsearchscreen.select");
        var labelEdit   = rosetta.GetText(RbFile.RadixSearch, "view.radixsearchscreen.edit");
        var labelDelete = rosetta.GetText(RbFile.RadixSearch, "view.radixsearchscreen.delete");

        var rows = new List<HoroscopeSearchRow>();
        foreach (var horoscope in matches.OrderBy(h => h.Name))
        {
            var full = await repository.FetchAsync(horoscope.Id);
            if (full is null) continue;

            var preferred = full.DateTimes.FirstOrDefault(dt => dt.IsPreferred)
                         ?? full.DateTimes.FirstOrDefault();

            rows.Add(new HoroscopeSearchRow(
                HoroscopeId:     full.Id,
                Name:            full.Name,
                DisplayDateTime: preferred?.OriginalInput is { } input ? StoredDateText.Localized(input, rosetta) : "—",
                DisplayLocation: string.IsNullOrWhiteSpace(full.PlaceName) ? "—" : full.PlaceName,
                Latitude:        full.Latitude ?? 0.0,
                Longitude:       full.Longitude ?? 0.0,
                JulianDate:      preferred?.JulianDate ?? 0.0,
                TimeZoneOffsetHours: ParseTimeZoneOffset(preferred?.TimeZoneIdentifier),
                Gregorian:       IsGregorian(preferred?.OriginalInput),
                LabelSelect:     labelSelect,
                LabelEdit:       labelEdit,
                LabelDelete:     labelDelete));
        }
        return rows;
    }

    /// <summary>
    /// Parses a time zone identifier like "+01:00:00", "-05:30" or "+02:00" into decimal hours.
    /// Returns 0.0 when the identifier is missing or cannot be read.
    /// </summary>
    public static double ParseTimeZoneOffset(string? identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier) || identifier.Length < 2) return 0.0;
        var sign = identifier[0] switch { '-' => -1.0, '+' => 1.0, _ => 0.0 };
        if (sign == 0.0) return 0.0;
        var parts = identifier[1..].Split(':');
        if (parts.Length < 2 || !int.TryParse(parts[0], out var hours) || !int.TryParse(parts[1], out var minutes))
            return 0.0;
        var seconds = parts.Length > 2 && int.TryParse(parts[2], out var s) ? s : 0;
        return sign * (hours + minutes / 60.0 + seconds / 3600.0);
    }

    /// <summary>
    /// False when the original input shows the Julian calendar: the mark "Jul." (input screens) or a date
    /// ending in 'j' (AAF import, e.g. "AAF 4.10.1582j ..."). True otherwise.
    /// </summary>
    public static bool IsGregorian(string? originalInput)
    {
        if (string.IsNullOrWhiteSpace(originalInput)) return true;
        var parts = originalInput.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Contains("Jul.")) return false;
        return !(parts.Length > 1 && parts[0] == "AAF" && parts[1].EndsWith('j'));
    }

    public static FullChart CalculateChart(HoroscopeSearchRow row, FactorConfig? factorConfig = null, CalculationConfig? calculationConfig = null)
    {
        var factorsToUse = factorConfig.HasValue
            ? factorConfig.Value.Settings.Where(s => s.IsUsed).Select(s => s.Factor).ToList()
            : new List<Factors>
            {
                Factors.Sun, Factors.Moon, Factors.Mercury, Factors.Venus,
                Factors.Mars, Factors.Jupiter, Factors.Saturn, Factors.Pluto
            };

        var calcConfig = calculationConfig ?? CalculationConfig.Default;
        var request = new CalcRequest(
            julianDay: row.JulianDate,
            factorsToUse: factorsToUse,
            houseSystem: calcConfig.HouseSystem.SeId(),
            seFlags: 258,
            latitude:  row.Latitude,
            longitude: row.Longitude,
            height: 0.0,
            configData: calcConfig
        );
        return AstronCalcOrchestrator.PerformCalculation(request);
    }
}
