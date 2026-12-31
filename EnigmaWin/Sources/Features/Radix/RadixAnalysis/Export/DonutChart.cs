// DonutChart.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using EnigmaWin.Sources.Features.Shared.Charts;
using EnigmaWin.Sources.Features.Shared.Conversion;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.Export;

/// <summary>Donut chart with a legend next to it, for exports: the charts on the screen can only be drawn when they are
/// visible. Uses the same colors. Values of zero are left out.</summary>
public sealed class DonutChart : FrameworkElement
{
    private const double Diameter   = 190;
    private const double HoleRatio  = 0.55;
    private const double LegendX    = Diameter + 28;
    private const double LegendLine = 21;
    private const double Swatch     = 12;

    private readonly List<(string Label, double Value, Color Color)> _slices;

    /// <summary>Colors according to the position in the list.</summary>
    public DonutChart(IEnumerable<(string Label, double Value)> values)
        : this(values.Select((v, i) => (v.Label, v.Value, PieChartHelper.DefaultColorAt(i)))) { }

    public DonutChart(IEnumerable<(string Label, double Value, Color Color)> values) =>
        _slices = values.Where(v => v.Value > 0).ToList();

    protected override Size MeasureOverride(Size availableSize)
    {
        if (_slices.Count == 0) return new Size();
        var legendWidth = _slices.Max(s => Legend(s.Label, s.Value).Width);
        return new Size(LegendX + Swatch + 6 + legendWidth, Math.Max(Diameter, _slices.Count * LegendLine));
    }

    protected override void OnRender(DrawingContext context)
    {
        var total  = _slices.Sum(s => s.Value);
        var center = new Point(Diameter / 2, DesiredSize.Height / 2);
        var angle  = 0.0;
        var line   = center.Y - _slices.Count * LegendLine / 2;

        foreach (var (label, value, color) in _slices)
        {
            var brush = new SolidColorBrush(color);
            var sweep = 360 * value / total;
            context.DrawGeometry(brush, new Pen(Brushes.White, 1), Slice(center, angle, sweep));
            angle += sweep;

            var text = Legend(label, value);
            context.DrawRectangle(brush, null, new Rect(LegendX, line + (LegendLine - Swatch) / 2, Swatch, Swatch));
            context.DrawText(text, new Point(LegendX + Swatch + 6, line + (LegendLine - text.Height) / 2));
            line += LegendLine;
        }
    }

    private static Geometry Slice(Point center, double start, double sweep)
    {
        const double outer = Diameter / 2;
        const double inner = outer * HoleRatio;
        if (sweep >= 359.999)
            return new CombinedGeometry(GeometryCombineMode.Exclude,
                new EllipseGeometry(center, outer, outer), new EllipseGeometry(center, inner, inner));

        // Clockwise, starting at the top.
        Point At(double radius, double degrees)
        {
            var radians = degrees * Math.PI / 180;
            return new Point(center.X + radius * Math.Sin(radians), center.Y - radius * Math.Cos(radians));
        }

        var end    = start + sweep;
        var figure = new PathFigure { StartPoint = At(outer, start), IsClosed = true };
        figure.Segments.Add(new ArcSegment(At(outer, end), new Size(outer, outer), 0, sweep > 180, SweepDirection.Clockwise, true));
        figure.Segments.Add(new LineSegment(At(inner, end), true));
        figure.Segments.Add(new ArcSegment(At(inner, start), new Size(inner, inner), 0, sweep > 180, SweepDirection.Counterclockwise, true));
        return new PathGeometry([figure]);
    }

    private static FormattedText Legend(string label, double value) => new(
        $"{label} ({DecimalFormat.Trimmed(value, 1)})", CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
        new Typeface("Segoe UI"), 13, Brushes.Black, 1.0);
}
