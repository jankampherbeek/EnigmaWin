// WavesChartView.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.ComponentModel;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWin.Sources.Features.Shared.UI;
using Microsoft.Win32;
using ScottPlot.WPF;

namespace EnigmaWin.Sources.Features.Periods.CyclesWaves.UI;

public partial class WavesChartView : UserControl
{
    private readonly WpfPlot _wpfPlot = new();
    private WavesChartViewModel? _vm;

    public WavesChartView()
    {
        InitializeComponent();
        _wpfPlot.Plot.FigureBackground.Color = ScottPlot.Colors.White;
        _wpfPlot.SizeChanged += (_, _) => ApplyPlot();
        ChartPanel.Children.Add(_wpfPlot);
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_vm is not null)
        {
            _vm.PropertyChanged    -= OnVmPropertyChanged;
            _vm.ExportRequested    -= OnExportRequested;
            _vm.ExportPngRequested -= OnExportPngRequested;
        }

        _vm = DataContext as WavesChartViewModel;

        if (_vm is not null)
        {
            _vm.PropertyChanged    += OnVmPropertyChanged;
            _vm.ExportRequested    += OnExportRequested;
            _vm.ExportPngRequested += OnExportPngRequested;
        }

        ApplyPlot();
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(WavesChartViewModel.PlotActions))
            ApplyPlot();
    }

    private void ApplyPlot()
    {
        if (_vm is null) { _wpfPlot.Reset(); _wpfPlot.Refresh(); return; }
        _vm.ApplyPlot(_wpfPlot);
    }

    private void OnExportRequested(object? sender, EventArgs e)
    {
        if (_vm is null) return;
        var dlg = new SaveFileDialog
        {
            Title = _vm.LabelExportCsv,
            FileName = FileDialogTexts.FileName(RbFile.Localizable, "view.waves.title", "view.waves.tab.positions") + ".csv",
            Filter = FileDialogTexts.Csv
        };
        if (dlg.ShowDialog() != true) return;
        File.WriteAllBytes(dlg.FileName, Encoding.UTF8.GetBytes(_vm.BuildCsv()));
    }

    private void OnExportPngRequested(object? sender, EventArgs e)
    {
        if (_vm is null) return;
        var dlg = new SaveFileDialog
        {
            Title = _vm.LabelExportPng,
            FileName = FileDialogTexts.FileName(RbFile.Localizable, "view.waves.title", "view.waves.tab.chart") + ".png",
            Filter = FileDialogTexts.Png
        };
        if (dlg.ShowDialog() != true) return;
        _wpfPlot.Plot.SavePng(dlg.FileName, (int)_wpfPlot.ActualWidth, (int)_wpfPlot.ActualHeight);
    }

    private void OnTableScrollChanged(object sender, ScrollChangedEventArgs e) =>
        HeaderScroll.ScrollToHorizontalOffset(e.HorizontalOffset);

    private void OnHelpClicked(object sender, RoutedEventArgs e) =>
        HelpWindow.ShowFor(this, RbFile.Localizable, "view.waves.chart.help");

    private void OnFactsheetClicked(object sender, RoutedEventArgs e) =>
        FactsheetWindow.ShowFor(this, "waves");
}
