// DeclDiagramGlyphLayoutTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Collections.Generic;
using System.Windows;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Declinations.UI;

namespace EnigmaWintest.Features.Radix.RadixAnalysis.Declinations;

/// <summary>Tests for the positions of the glyphs in the declination diagram, same cases as in the Apple version.</summary>
[TestFixture]
public class DeclDiagramGlyphLayoutTests
{
    private static IReadOnlyList<double> Layout(params Point[] points) =>
        DeclDiagramGlyphLayout.XPositions(points, 20, 0, 500);

    [Test]
    public void GlyphsThatDoNotOverlap_KeepTheirPosition() =>
        Assert.That(Layout(new(100, 100), new(100, 121), new(125, 100)), Is.EqualTo(new[] { 100.0, 100.0, 125.0 }));

    [Test]
    public void OverlappingGlyphs_MoveToTheNearestFreePositionBesideTheFirst() =>
        Assert.That(Layout(new(100, 100), new(103, 105), new(99, 98)), Is.EqualTo(new[] { 100.0, 120.0, 80.0 }));

    [Test]
    public void ShiftedGlyphs_StayInsideTheDiagram() =>
        Assert.That(Layout(new(5, 100), new(2, 100)), Is.EqualTo(new[] { 5.0, 25.0 }));
}
