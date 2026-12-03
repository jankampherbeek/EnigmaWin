// DeclinationMidpointsView.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Features.ChartDrawing;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.Declinations.UI;

public partial class DeclinationMidpointsView : UserControl
{
    public DeclinationMidpointsView()
    {
        InitializeComponent();
    }

    private void OnFactsheetClicked(object sender, RoutedEventArgs e)
    {
        var rosetta = ((App)Application.Current).Services.GetRequiredService<IRosetta>();
        new DeclinationsFactsheetWindow(rosetta) { Owner = Window.GetWindow(this) }.ShowDialog();
    }

    private void OnExportClicked(object sender, RoutedEventArgs e)
    {
        if (DataContext is not DeclinationMidpointsViewModel vm || !vm.HasData) return;

        var dlg = new SaveFileDialog
        {
            Title      = vm.LabelExportImage,
            FileName   = "Declination midpoints",
            Filter     = "PNG Image (*.png)|*.png|PDF Document (*.pdf)|*.pdf",
            DefaultExt = ".png"
        };
        if (dlg.ShowDialog(Window.GetWindow(this)) != true) return;

        var pngBytes = RenderArcToPng(vm);
        if (dlg.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            var rgb = WheelExportService.ExtractRgbPixels(pngBytes, out var width, out var height);
            File.WriteAllBytes(dlg.FileName, WheelExportService.BuildPdf(rgb, width, height));
        }
        else
        {
            File.WriteAllBytes(dlg.FileName, pngBytes);
        }
    }

    private void OnExportListClicked(object sender, RoutedEventArgs e)
    {
        if (DataContext is not DeclinationMidpointsViewModel vm || !vm.HasData) return;

        var dlg = new SaveFileDialog
        {
            Title      = vm.LabelExportList,
            FileName   = "Declination midpoints.pdf",
            Filter     = "PDF Document (*.pdf)|*.pdf",
            DefaultExt = ".pdf"
        };
        if (dlg.ShowDialog(Window.GetWindow(this)) != true) return;

        var chartName = ((App)Application.Current).Services.GetService<IChartSession>()?.Selected?.Name ?? "";
        DeclinationsListPdfExporter.Export(dlg.FileName, vm.LabelTitle, chartName, vm.ExportColumns, vm.ExportRows);
    }

    /// <summary>Renders a fresh off-screen arc diagram, so the on-screen canvas is not re-laid out.</summary>
    private static byte[] RenderArcToPng(DeclinationMidpointsViewModel vm)
    {
        const int width  = 1200;
        const int height = (int)(width / 1.30);

        var canvas = new DeclArcCanvas
        {
            Items      = vm.ArcItems,
            NorthLabel = vm.LabelNorth,
            SouthLabel = vm.LabelSouth,
            Orb        = vm.OrbDeg
        };
        canvas.Measure(new Size(width, height));
        canvas.Arrange(new Rect(0, 0, width, height));
        canvas.UpdateLayout();

        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(canvas);

        using var ms = new MemoryStream();
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        encoder.Save(ms);
        return ms.ToArray();
    }

    private void OnHelpClicked(object sender, RoutedEventArgs e)
    {
        var rosetta = ((App)Application.Current).Services.GetRequiredService<IRosetta>();
        new DeclinationsHelpWindow(rosetta, "declinations.midpoints.help") { Owner = Window.GetWindow(this) }.ShowDialog();
    }
}
