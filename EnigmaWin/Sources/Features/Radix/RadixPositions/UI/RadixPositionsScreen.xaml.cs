// RadixPositionsScreen.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWin.Sources.Features.Shared.UI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;

namespace EnigmaWin.Sources.Features.Radix.RadixPositions.UI;

public partial class RadixPositionsScreen : UserControl
{
    private readonly RadixPositionsViewModel _viewModel;
    private IChartSession? _chartSession;

    public RadixPositionsScreen()
    {
        var rosetta = (Application.Current as App)?.Services.GetRequiredService<IRosetta>()
                      ?? throw new InvalidOperationException("IRosetta not available");
        var configContext = (Application.Current as App)?.Services.GetService<IConfigContext>();
        _viewModel = new RadixPositionsViewModel(rosetta, configContext);

        InitializeComponent();
        DataContext = _viewModel;

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;

        ResolveChartSession();
        if (_chartSession != null)
            _viewModel.LoadChart(_chartSession.SelectedChart);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ResolveChartSession();
        if (_chartSession is INotifyPropertyChanged notify)
            notify.PropertyChanged += OnSessionPropertyChanged;
        if (_chartSession != null)
            _viewModel.LoadChart(_chartSession.SelectedChart);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_chartSession is INotifyPropertyChanged notify)
            notify.PropertyChanged -= OnSessionPropertyChanged;
    }

    private void OnSessionPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(IChartSession.SelectedChart) || _chartSession == null)
            return;

        Application.Current.Dispatcher.BeginInvoke(() => _viewModel.LoadChart(_chartSession.SelectedChart));
    }

    private void OnExportPdfClicked(object sender, RoutedEventArgs e)
    {
        if (!_viewModel.HasData) return;

        var dlg = new SaveFileDialog
        {
            Title      = _viewModel.LabelExportPdf,
            FileName   = FileDialogTexts.FileName(RbFile.RadixPositions, "positions.title") + ".pdf",
            Filter     = FileDialogTexts.Pdf,
            DefaultExt = ".pdf"
        };
        var window = Window.GetWindow(this)!;
        if (dlg.ShowDialog(window) != true) return;

        try
        {
            PositionsPdfExporter.Export(dlg.FileName, _viewModel.LabelTitle, ChartCaption.FromSession(), _viewModel.ExportTables);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(window, _viewModel.LabelExportError, _viewModel.LabelExportPdf, MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OnHelpClicked(object sender, RoutedEventArgs e) =>
        HelpWindow.ShowFor(this, RbFile.RadixPositions, "positions.help");

    private void ResolveChartSession()
    {
        if (_chartSession != null) return;
        if (Application.Current is App app)
            _chartSession = app.Services.GetService<IChartSession>();
    }
}
