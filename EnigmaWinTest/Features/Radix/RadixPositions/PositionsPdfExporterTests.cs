// PositionsPdfExporterTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.IO;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Radix.RadixPositions.UI;
using EnigmaWin.Sources.Features.Shared.Glyphs;
using EnigmaWin.Sources.Features.Shared.UI;

namespace EnigmaWintest.Features.Radix.RadixPositions;

[TestFixture]
public class PositionsPdfExporterTests
{
    private static readonly ChartCaption Caption = new("Test chart", "Placidus");

    private static PositionsPdfTable Table(int rowCount) => new(
        [("", 30), ("Length", 100), ("Sp", 35)],
        Enumerable.Range(0, rowCount).Select(_ => (IReadOnlyList<PositionsPdfCell>)
        [
            new("", GlyphSelector.GetGlyphForFactor(Factors.Sun)),
            new("12\u00b034'56\"", GlyphSelector.GetGlyphForSign(Signs.Leo)),
            new("R")
        ]).ToList());

    [TestCase(14, 12, 1)]
    [TestCase(20, 12, 2)]
    [TestCase(70, 12, 3)]
    public void LongTables_ContinueOnNextPage(int factors, int cusps, int pages)
    {
        using var document = PositionsPdfExporter.CreateDocument("Positions", Caption, [Table(factors), Table(cusps)]);
        Assert.That(document.PageCount, Is.EqualTo(pages));
    }

    [Test]
    public void Export_WritesFile()
    {
        var path = Path.Combine(Path.GetTempPath(), $"enigma-{Guid.NewGuid()}.pdf");
        try
        {
            PositionsPdfExporter.Export(path, "Positions", Caption, [Table(14), Table(12)]);
            Assert.That(new FileInfo(path).Length, Is.GreaterThan(0));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
