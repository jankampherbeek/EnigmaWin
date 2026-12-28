// ExportCaptionTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EnigmaWin.Sources.Features.ChartDrawing;
using EnigmaWin.Sources.Features.ChartDrawing.UI;
using EnigmaWin.Sources.Features.ChartDrawing.WheelDrawing;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Declinations.UI;
using EnigmaWin.Sources.Features.Shared.UI;
using EnigmaWin.Sources.Features.Synastry.UI;

namespace EnigmaWintest.Features.ChartDrawing;

/// <summary>Name and calculation settings above exported drawings and in exported lists.</summary>
[TestFixture]
[Apartment(ApartmentState.STA)]
public class ExportCaptionTests
{
    private const string Config = "Placidus \u00b7 Geocentric \u00b7 Tropical";

    private static int HeightOf(ChartCaption caption)
    {
        var drawing = new RenderTargetBitmap(400, 300, 96, 96, PixelFormats.Pbgra32);
        var png = WheelExportService.ToPng(drawing, caption);
        WheelExportService.ExtractRgbPixels(png, out var width, out var height);
        Assert.That(width, Is.EqualTo(400));
        return height;
    }

    [Test]
    public void Caption_IsAddedAboveTheDrawing()
    {
        Assert.Multiple(() =>
        {
            Assert.That(HeightOf(ChartCaption.Empty), Is.EqualTo(300));
            Assert.That(HeightOf(new ChartCaption("Test", Config)), Is.GreaterThan(HeightOf(new ChartCaption("Test", ""))));
            Assert.That(HeightOf(new ChartCaption("Test", Config + "\n" + Config)),
                Is.GreaterThan(HeightOf(new ChartCaption("Test", Config))));
        });
    }

    [Test]
    public void Lists_AreExportedWithSettings()
    {
        var path = Path.Combine(Path.GetTempPath(), $"enigma-{Guid.NewGuid()}.pdf");
        try
        {
            DeclinationsListPdfExporter.Export(path, "Title", new ChartCaption("Test", Config),
                [new DeclListColumn("Factor", 60)], [[new DeclListCell("1")]]);
            Assert.That(new FileInfo(path).Length, Is.GreaterThan(0));

            SynastryAspectComparisonPdfExporter.Export(path,
                new SynastryAspectComparisonPdfLabels("Title", "A", "B", "1", "2", "Orb", Config + "\n" + Config), [], []);
            Assert.That(new FileInfo(path).Length, Is.GreaterThan(0));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
