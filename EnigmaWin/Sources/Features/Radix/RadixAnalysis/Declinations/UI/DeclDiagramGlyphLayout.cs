// DeclDiagramGlyphLayout.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.Declinations.UI;

/// <summary>Keeps the glyphs in the declination diagram apart.</summary>
public static class DeclDiagramGlyphLayout
{
    /// <summary>The horizontal positions for the centres of the glyphs. The vertical position (the declination) never
    /// changes: a small vertical shift could show a point as out of bounds that is not.</summary>
    /// <param name="points">The exact positions; earlier points take precedence.</param>
    /// <param name="spacing">The minimal distance between two glyphs, horizontally or vertically.</param>
    /// <param name="minX">Left side of the range for shifted glyphs.</param>
    /// <param name="maxX">Right side of the range for shifted glyphs.</param>
    public static IReadOnlyList<double> XPositions(IReadOnlyList<Point> points, double spacing, double minX, double maxX)
    {
        var placed = new List<Point>(points.Count);
        foreach (var point in points)
        {
            // Only glyphs at about the same height can overlap.
            var neighbours = placed.Where(p => Math.Abs(p.Y - point.Y) < spacing).Select(p => p.X).ToList();
            var x = neighbours
                .SelectMany(n => new[] { n - spacing, n + spacing })
                .Where(c => c >= minX && c <= maxX)
                .Prepend(point.X)
                .Where(c => neighbours.All(n => Math.Abs(n - c) >= spacing - 0.001))
                .OrderBy(c => Math.Abs(c - point.X))
                .DefaultIfEmpty(point.X)
                .First();
            placed.Add(new Point(x, point.Y));
        }
        return placed.Select(p => p.X).ToList();
    }
}
