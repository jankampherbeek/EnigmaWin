// HarmonicsScreen.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using Microsoft.Extensions.DependencyInjection;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.Harmonics.UI;

public partial class HarmonicsScreen : UserControl
{
    private readonly HarmonicsScreenViewModel _viewModel;
    private IChartSession? _chartSession;

    public HarmonicsScreen()
    {
        var app           = (App)Application.Current;
        var rosetta       = app.Services.GetRequiredService<IRosetta>();
        var configContext = app.Services.GetRequiredService<IConfigContext>();

        _viewModel    = new HarmonicsScreenViewModel(rosetta, configContext);
        _chartSession = app.Services.GetService<IChartSession>();

        if (_chartSession is INotifyPropertyChanged notify)
            notify.PropertyChanged += OnSessionPropertyChanged;

        InitializeComponent();
        DataContext = _viewModel;

        _viewModel.LoadChart(_chartSession?.SelectedChart);

        Unloaded += (_, _) =>
        {
            if (_chartSession is INotifyPropertyChanged n) n.PropertyChanged -= OnSessionPropertyChanged;
        };
    }

    private void OnSessionPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(IChartSession.SelectedChart) || _chartSession == null) return;
        Application.Current.Dispatcher.BeginInvoke(() => _viewModel.LoadChart(_chartSession.SelectedChart));
    }

    /// <summary>ViewModel of the screen that contains the view: the views of the tabs only know their own part.</summary>
    public static HarmonicsScreenViewModel? ViewModelOf(DependencyObject view)
    {
        for (DependencyObject? current = view; current is not null; current = VisualTreeHelper.GetParent(current))
            if (current is HarmonicsScreen screen) return screen._viewModel;
        return null;
    }
}
