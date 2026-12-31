// RadixPositionsModel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Shared.Conversion;
using EnigmaWin.Sources.Features.Shared.Glyphs;
using EnigmaWin.Sources.Features.Speed;

namespace EnigmaWin.Sources.Features.Radix.RadixPositions.UI;

public sealed class RadixPositionsModel
{
    public sealed record PlanetPositionRow(
        string Glyph,
        string LongitudeDms,
        string LongitudeSignGlyph,
        string Speed,
        string Latitude,
        string RightAscension,
        string Declination,
        string Distance,
        string Azimuth,
        string Altitude,
        bool IsEvenRow);

    public sealed record CuspPositionRow(
        string Cusp,
        string LongitudeDms,
        string LongitudeSignGlyph,
        string RightAscension,
        string Declination,
        string Azimuth,
        string Altitude,
        bool IsEvenRow);

    private static readonly Factors[] AngularFactors =
        [Factors.Ascendant, Factors.Mc, Factors.EastPoint, Factors.Vertex];

    /// <param name="ascendantLabel">Label of the ascendant row, used when the chart has no cusps.</param>
    /// <param name="mcLabel">Label of the MC row, used when the chart has no cusps.</param>
    /// <param name="calculationConfig">Settings with the percentages for slow and stationary; default settings if null.</param>
    public (IReadOnlyList<PlanetPositionRow> PlanetRows, IReadOnlyList<CuspPositionRow> CuspRows) BuildRows(
        FullChart chart,
        FactorConfig? factorConfig = null,
        string ascendantLabel = "Asc",
        string mcLabel = "MC",
        CalculationConfig? calculationConfig = null)
    {
        var planetRows = BuildPlanetRows(chart, factorConfig, calculationConfig ?? CalculationConfig.Default);
        var cuspRows   = BuildCuspRows(chart, ascendantLabel, mcLabel);
        return (planetRows, cuspRows);
    }

    private static List<PlanetPositionRow> BuildPlanetRows(
        FullChart chart, FactorConfig? factorConfig, CalculationConfig calculationConfig)
    {
        IEnumerable<Factors> orderedFactors;
        if (factorConfig != null)
        {
            orderedFactors = factorConfig.Value.Settings
                .Where(s => s.IsUsed)
                .Select(s => s.Factor);
        }
        else
        {
            orderedFactors = new[]
            {
                Factors.Sun, Factors.Moon, Factors.Mercury, Factors.Venus,
                Factors.Mars, Factors.Jupiter, Factors.Saturn, Factors.Pluto
            };
        }

        var omitted = chart.OmittedFactors ?? [];
        var hp      = chart.HousePositions;
        var result  = new List<PlanetPositionRow>();
        var rowIndex = 0;

        foreach (var factor in orderedFactors)
        {
            if (omitted.Contains(factor))
                continue;

            if (AngularFactors.Contains(factor))
            {
                var pos = AngularPositionFor(factor, hp);
                if (pos == null) continue;
                var (longitudeDms, longitudeSignGlyph) = FormatLongitude(pos.Longitude);
                result.Add(new PlanetPositionRow(
                    Glyph:              GlyphSelector.GetGlyphForFactor(factor),
                    LongitudeDms:       longitudeDms,
                    LongitudeSignGlyph: longitudeSignGlyph,
                    Speed:              string.Empty,   // no speed indication for angular points
                    Latitude:           "-",
                    RightAscension:     PositionInDegreesConversion.DoubleToDms(pos.RightAscension),
                    Declination:        PositionInDegreesConversion.DoubleToDms(pos.Declination),
                    Distance:           "-",
                    Azimuth:            PositionInDegreesConversion.DoubleToDms(pos.Horizontal.Azimuth),
                    Altitude:           PositionInDegreesConversion.DoubleToDms(pos.Horizontal.Altitude),
                    IsEvenRow:          rowIndex++ % 2 == 0
                ));
                continue;
            }

            if (!chart.Coordinates.TryGetValue(factor, out var fullPosition))
                continue;

            var ecliptical = fullPosition.Ecliptical.FirstOrDefault();
            var equatorial = fullPosition.Equatorial.FirstOrDefault();
            var horizontal = fullPosition.Horizontal.FirstOrDefault();

            if (ecliptical == null && equatorial == null && horizontal == null)
                continue;

            var (longDms, longSignGlyph) = FormatLongitude(ecliptical?.MainPos);

            result.Add(new PlanetPositionRow(
                Glyph:              GlyphSelector.GetGlyphForFactor(factor),
                LongitudeDms:       longDms,
                LongitudeSignGlyph: longSignGlyph,
                Speed:              FormatSpeed(ecliptical?.MainPosSpeed, factor, calculationConfig),
                Latitude:           FormatDms(ecliptical?.Deviation),
                RightAscension:     FormatDms(equatorial?.MainPos),
                Declination:        FormatDms(equatorial?.Deviation),
                Distance:           FormatDistance(ecliptical?.Distance),
                Azimuth:            FormatDms(horizontal?.Azimuth),
                Altitude:           FormatDms(horizontal?.Altitude),
                IsEvenRow:          rowIndex++ % 2 == 0
            ));
        }

        return result;
    }

    private static FullCuspPosition? AngularPositionFor(Factors factor, HousePositions hp) => factor switch
    {
        Factors.Ascendant  => hp.Ascendant,
        Factors.Mc         => hp.Midheaven,
        Factors.EastPoint  => hp.Eastpoint,
        Factors.Vertex     => hp.Vertex,
        _                  => null,
    };

    /// <summary>Rows for the house cusps, numbered from 1. Without cusps (house system 'No houses')
    /// only the ascendant and MC.</summary>
    private static List<CuspPositionRow> BuildCuspRows(FullChart chart, string ascendantLabel, string mcLabel)
    {
        var houses = chart.HousePositions;
        List<(string Label, FullCuspPosition Cusp)> rows = houses.Cusps.Length == 0
            ? [(ascendantLabel, houses.Ascendant), (mcLabel, houses.Midheaven)]
            : houses.Cusps.Select((c, i) => ((i + 1).ToString(), c)).ToList();

        var result = new List<CuspPositionRow>();
        for (var i = 0; i < rows.Count; i++)
        {
            var (label, cusp) = rows[i];
            var (longitudeDms, longitudeSignGlyph) = FormatLongitude(cusp.Longitude);

            result.Add(new CuspPositionRow(
                Cusp:               label,
                LongitudeDms:       longitudeDms,
                LongitudeSignGlyph: longitudeSignGlyph,
                RightAscension:     PositionInDegreesConversion.DoubleToDms(cusp.RightAscension),
                Declination:        PositionInDegreesConversion.DoubleToDms(cusp.Declination),
                Azimuth:            PositionInDegreesConversion.DoubleToDms(cusp.Horizontal.Azimuth),
                Altitude:           PositionInDegreesConversion.DoubleToDms(cusp.Horizontal.Altitude),
                IsEvenRow:          i % 2 == 0
            ));
        }

        return result;
    }

    private static (string Dms, string SignGlyph) FormatLongitude(double? value)
    {
        if (!value.HasValue)
            return ("-", string.Empty);

        var (dmsString, sign, success) = PositionInDegreesConversion.DoubleToDmsSign(value.Value);
        if (!success || sign == null)
            return (PositionInDegreesConversion.DoubleToDms(value.Value), string.Empty);

        return (dmsString, GlyphSelector.GetGlyphForSign(sign.Value));
    }

    /// <summary>Abbreviation of the speed type, empty for a factor with a normal direct speed.</summary>
    private static string FormatSpeed(double? speed, Factors factor, CalculationConfig calculationConfig)
    {
        if (!speed.HasValue)
            return "-";

        var speedType = SpeedOrchestrator.Determine(speed.Value, factor, calculationConfig);
        return speedType == SpeedType.Direct ? string.Empty : speedType.Abbreviation();
    }

    private static string FormatDms(double? value) =>
        value.HasValue ? PositionInDegreesConversion.DoubleToDms(value.Value) : "-";

    private static string FormatDistance(double? value) =>
        value.HasValue ? DecimalFormat.Fixed(value.Value, 6) : "-";
}
