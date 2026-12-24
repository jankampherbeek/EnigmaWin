// RadixOverviewScreen.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using EnigmaWin.Sources.AppShell.Navigation;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Data.Horoscope;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using Microsoft.Extensions.DependencyInjection;

namespace EnigmaWin.Sources.Features.Radix.RadixOverview.UI;

public partial class RadixOverviewScreen : UserControl
{
    private RadixOverviewViewModel? _vm;

    public RadixOverviewScreen()
    {
        InitializeComponent();

        if (Application.Current is not App app) return;

        var chartSession        = app.Services.GetRequiredService<IChartSession>();
        var navigationService   = app.Services.GetRequiredService<INavigationService>();
        var rosetta             = app.Services.GetRequiredService<IRosetta>();
        var horoscopeRepository = app.Services.GetRequiredService<IHoroscopeRepository>();

        _vm = new RadixOverviewViewModel(chartSession, navigationService, rosetta, horoscopeRepository,
            app.Services.GetRequiredService<IProgressiveSession>());
        DataContext = _vm;
    }

    private void OnNewChartClicked(object sender, RoutedEventArgs e)
    {
        _vm?.NewChart();
    }

    private void OnSearchChartClicked(object sender, RoutedEventArgs e)
    {
        _vm?.SearchChart();
    }

    private void OnRowClicked(object sender, MouseButtonEventArgs e)
    {
        if (_vm is not null && sender is FrameworkElement { DataContext: SessionChartRow row })
            _vm.Select(row);
    }

    private async void OnEditClicked(object sender, RoutedEventArgs e)
    {
        if (_vm is not null && sender is FrameworkElement { Tag: SessionChartRow row })
            await _vm.EditAsync(row);
    }

    private async void OnDeleteClicked(object sender, RoutedEventArgs e)
    {
        if (_vm is null || sender is not FrameworkElement { Tag: SessionChartRow row }) return;

        var horoscope = await _vm.PrepareDeleteAsync(row);
        if (horoscope is null) return;

        var msg = await _vm.DeleteMessageForAsync(horoscope);
        var result = MessageBox.Show(Window.GetWindow(this), msg, _vm.LabelDeleteTitle,
            MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
            await _vm.DeleteAsync(row, horoscope);
    }

    private async void OnSaveClicked(object sender, RoutedEventArgs e)
    {
        if (_vm is not null && sender is FrameworkElement { Tag: SessionChartRow row })
            await _vm.SaveAsync(row);
    }

    private void OnHelpClicked(object sender, RoutedEventArgs e)
    {
        if (_vm is null) return;
        MessageBox.Show(Window.GetWindow(this), _vm.HelpText, _vm.LabelHelpTitle, MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
