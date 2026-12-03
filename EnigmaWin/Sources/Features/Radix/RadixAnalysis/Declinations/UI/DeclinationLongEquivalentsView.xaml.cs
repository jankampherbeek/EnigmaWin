// DeclinationLongEquivalentsView.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Features.ChartDrawing;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.Declinations.UI;

public partial class DeclinationLongEquivalentsView : UserControl
{
    public DeclinationLongEquivalentsView()
    {
        InitializeComponent();
    }

    private void OnDialTypeClicked(object sender, RoutedEventArgs e)
    {
        if (DataContext is not DeclinationLongEquivalentsViewModel vm) return;
        var tag = (sender as Button)?.Tag?.ToString();
        var newType = tag switch
        {
            "360" => (DrawingTypes?)DrawingTypes.Dial360,
            "90"  => (DrawingTypes?)DrawingTypes.Dial90,
            "45"  => (DrawingTypes?)DrawingTypes.Dial45,
            _     => (DrawingTypes?)null
        };
        if (newType is not null)
            vm.SetDrawingType(newType.Value);
    }

    private void OnFactsheetClicked(object sender, RoutedEventArgs e)
    {
        var rosetta = ((App)Application.Current).Services.GetRequiredService<IRosetta>();
        new DeclinationsFactsheetWindow(rosetta) { Owner = Window.GetWindow(this) }.ShowDialog();
    }

    private void OnExportClicked(object sender, RoutedEventArgs e)
    {
        if (DataContext is not DeclinationLongEquivalentsViewModel vm || !vm.HasData) return;

        var dlg = new SaveFileDialog
        {
            Title      = vm.LabelExportImage,
            FileName   = "Longitude equivalents",
            Filter     = "PNG Image (*.png)|*.png|PDF Document (*.pdf)|*.pdf",
            DefaultExt = ".png"
        };
        if (dlg.ShowDialog(Window.GetWindow(this)) != true) return;

        var (data, canvasType) = vm.ExportWheel;
        if (dlg.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            WheelExportService.ExportToPdfAsync(data, vm.Theme, vm.ShowAspects, canvasType, dlg.FileName);
        else
            WheelExportService.ExportToPngAsync(data, vm.Theme, vm.ShowAspects, canvasType, dlg.FileName);
    }

    private void OnExportListClicked(object sender, RoutedEventArgs e)
    {
        if (DataContext is not DeclinationLongEquivalentsViewModel vm || !vm.HasData) return;

        var dlg = new SaveFileDialog
        {
            Title      = vm.LabelExportList,
            FileName   = "Longitude equivalents.pdf",
            Filter     = "PDF Document (*.pdf)|*.pdf",
            DefaultExt = ".pdf"
        };
        if (dlg.ShowDialog(Window.GetWindow(this)) != true) return;

        DeclinationsListPdfExporter.Export(dlg.FileName, vm.LabelTitle, SelectedChartName(),
                                           vm.ExportColumns, vm.ExportRows);
    }

    private static string SelectedChartName() =>
        ((App)Application.Current).Services.GetService<IChartSession>()?.Selected?.Name ?? "";

    private void OnHelpClicked(object sender, RoutedEventArgs e)
    {
        var rosetta = ((App)Application.Current).Services.GetRequiredService<IRosetta>();
        new DeclinationsHelpWindow(rosetta, "declinations.equiv.help") { Owner = Window.GetWindow(this) }.ShowDialog();
    }
}
