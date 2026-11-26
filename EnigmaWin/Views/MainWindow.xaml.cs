// MainWindow.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Features.About.UI;
using EnigmaWin.Sources.Features.GlyphOverView.UI;
using EnigmaWin.Sources.Features.Manual.UI;
using EnigmaWin.Sources.Features.Settings;
using EnigmaWin.Sources.Features.Settings.UI;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using Microsoft.Extensions.DependencyInjection;

namespace EnigmaWin.Views;

public partial class MainWindow : Window
{
    private bool _closeConfirmed;
    private ManualWindow? _manualWindow;

    public MainWindow()
    {
        InitializeComponent();
        Closing += OnClosing;
    }

    /// <summary>Warns about unsaved configuration changes before the application closes.</summary>
    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_closeConfirmed) return;
        var unsavedChanges = ((App)Application.Current).Services.GetRequiredService<IUnsavedChangesGuard>();
        if (!unsavedChanges.HasUnsavedChanges) return;

        e.Cancel = true;
        unsavedChanges.Perform(() =>
        {
            _closeConfirmed = true;
            // Close cannot be called while the window is closing; close again once this event is done.
            Dispatcher.BeginInvoke(Close);
        });
    }

    private void OnAboutClicked(object sender, RoutedEventArgs e)
    {
        var rosetta = ((App)Application.Current).Services.GetRequiredService<IRosetta>();
        new AboutWindow(rosetta) { Owner = this }.ShowDialog();
    }

    /// <summary>Opens the user manual, or brings it to the front when it is already open.</summary>
    private void OnManualExecuted(object sender, ExecutedRoutedEventArgs e)
    {
        if (_manualWindow is { IsLoaded: true })
        {
            _manualWindow.Activate();
            return;
        }
        var rosetta = ((App)Application.Current).Services.GetRequiredService<IRosetta>();
        _manualWindow = new ManualWindow(new ManualViewModel(rosetta), rosetta) { Owner = this };
        _manualWindow.Closed += (_, _) => _manualWindow = null;
        _manualWindow.Show();
    }

    private void OnGlyphOverviewClicked(object sender, RoutedEventArgs e)
    {
        var rosetta = ((App)Application.Current).Services.GetRequiredService<IRosetta>();
        new GlyphOverviewWindow(new GlyphOverviewViewModel(rosetta)) { Owner = this }.ShowDialog();
    }

    private void OnSettingsClicked(object sender, RoutedEventArgs e)
    {
        var rosetta = ((App)Application.Current).Services.GetRequiredService<IRosetta>();
        new SettingsWindow(new SettingsViewModel(rosetta, FileLocations.Current)) { Owner = this }.ShowDialog();
    }

    // Closing goes through OnClosing, which guards unsaved configuration changes.
    private void OnExitClicked(object sender, RoutedEventArgs e) => Close();
}
