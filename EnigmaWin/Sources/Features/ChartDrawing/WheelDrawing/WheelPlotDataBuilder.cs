// WheelPlotDataBuilder.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Aspects;
using EnigmaWin.Sources.Features.Shared.Glyphs;
using EnigmaWin.Sources.Features.Speed;

namespace EnigmaWin.Sources.Features.ChartDrawing.WheelDrawing;

/// <summary>
/// Builds a WheelPlotData from a FullChart for zodiac-based and French-style wheels.
/// Aspects are included when a UserConfiguration is provided.
/// </summary>
public static class WheelPlotDataBuilder
{
    public static WheelPlotData Build(FullChart chart, UserConfiguration? config = null)
    {
        var ascLong = chart.HousePositions.Ascendant.Longitude;
        var mcLong  = chart.HousePositions.Midheaven.Longitude;
        var cusps   = Array.ConvertAll(chart.HousePositions.Cusps, c => c.Longitude);

        var items = new List<WheelPlotItem>();
        var calcConfig = config?.CalculationConfig ?? CalculationConfig.Default;

        var drawnFactors = config != null
            ? config.FactorConfig.Settings.Where(s => s.IsDrawn).Select(s => s.Factor).ToHashSet()
            : null;

        foreach (var (factor, position) in chart.Coordinates)
        {
            if (factor.CalculationType() == CalculationTypes.Mundane) continue;
            if (factor.CalculationType() == CalculationTypes.Unknown) continue;
            if (position.Ecliptical.Length == 0) continue;
            if (drawnFactors != null && !drawnFactors.Contains(factor)) continue;

            var eclPos    = position.Ecliptical[0].MainPos;
            var speed     = position.Ecliptical[0].MainPosSpeed;
            var mundane   = WheelGeometry.MundaneAngle(eclPos, ascLong);
            var glyph     = GlyphSelector.GetGlyphForFactor(factor);
            var speedType = SpeedOrchestrator.Determine(speed, factor, calcConfig);
            var text      = PositionText(eclPos, speedType);

            items.Add(new WheelPlotItem(
                Factor: factor,
                Glyph: glyph,
                EclipticLongitude: eclPos,
                MundaneAngle: mundane,
                PlotAngle: mundane,
                PositionText: text,
                SpeedType: speedType));
        }

        var resolved    = GlyphOverlapResolver.Resolve(items);
        var aspectItems = config is not null
            ? BuildAspectItems(chart, resolved, ascLong, mcLong, config)
            : [];

        return new WheelPlotData(
            AscendantLongitude: ascLong,
            McLongitude: mcLong,
            CuspLongitudes: cusps,
            PlanetItems: resolved,
            HasTime: true,
            AspectItems: aspectItems);
    }

    private static WheelAspectItem[] BuildAspectItems(
        FullChart chart,
        WheelPlotItem[] planetItems,
        double ascLong,
        double mcLong,
        UserConfiguration config)
    {
        var foundAspects = AspectsOrchestrator.Calculate(
            chart,
            config.FactorConfig,
            config.AspectConfig,
            config.OrbConfig);

        // Ascendant and MC are drawn as cusp lines, not as planet items, so their angles are added separately.
        var angleAngles = new Dictionary<Factors, double>
        {
            [Factors.Ascendant] = WheelGeometry.MundaneAngle(ascLong, ascLong),
            [Factors.Mc]        = WheelGeometry.MundaneAngle(mcLong, ascLong)
        };

        return ToAspectItems(foundAspects, planetItems, config.AspectConfig, angleAngles);
    }

    /// <summary>
    /// Converts found aspects to drawable aspect items, using the mundane angles of the planet items
    /// and the aspect colors from the configuration. Aspects involving a factor that is not drawn are skipped.
    /// <paramref name="angleAngles"/> optionally supplies the angles of Ascendant and MC; aspects to these
    /// are marked with InvolvesAngle so they can be hidden when the birth time is hidden.
    /// </summary>
    public static WheelAspectItem[] ToAspectItems(
        IReadOnlyList<FoundAspect> foundAspects,
        WheelPlotItem[] planetItems,
        AspectConfig aspectConfig,
        IReadOnlyDictionary<Factors, double>? angleAngles = null)
    {
        if (foundAspects.Count == 0) return [];

        var angleMap = new Dictionary<Factors, double>();
        foreach (var item in planetItems)
            angleMap[item.Factor] = item.MundaneAngle;
        if (angleAngles is not null)
            foreach (var (factor, angle) in angleAngles)
                angleMap[factor] = angle;

        var colorMap = new Dictionary<Aspects, Color>();
        foreach (var setting in aspectConfig.Settings)
        {
            var c = setting.Color;
            colorMap[setting.Aspect] = Color.FromArgb(
                (byte)(c.Opacity * 255),
                (byte)(c.Red   * 255),
                (byte)(c.Green * 255),
                (byte)(c.Blue  * 255));
        }

        var result = new List<WheelAspectItem>();
        foreach (var found in foundAspects)
        {
            if (!angleMap.TryGetValue(found.Factor1, out var angle1)) continue;
            if (!angleMap.TryGetValue(found.Factor2, out var angle2)) continue;

            colorMap.TryGetValue(found.Aspect, out var color);
            var exactness = found.MaxOrb > 0
                ? Math.Max(0.0, 1.0 - found.Orb / found.MaxOrb)
                : 1.0;

            var involvesAngle = angleAngles is not null
                && (angleAngles.ContainsKey(found.Factor1) || angleAngles.ContainsKey(found.Factor2));
            result.Add(new WheelAspectItem(angle1, angle2, color, exactness, found.Aspect, involvesAngle));
        }

        return [.. result];
    }

    private static string PositionText(double longitude, SpeedType speedType)
    {
        var inSign   = longitude % 30.0;
        var totalMin = (int)(Math.Abs(inSign) * 60);
        var deg      = totalMin / 60;
        var min      = totalMin % 60;
        var base_    = $"{deg}°{min:D2}'";
        return speedType == SpeedType.Direct ? base_ : $"{base_} {speedType.Abbreviation()}";
    }
}
