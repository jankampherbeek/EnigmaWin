// ChartNameHeader.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using Microsoft.Extensions.DependencyInjection;

namespace EnigmaWin.Sources.Features.Shared.UI;

/// <summary>
/// Shows the name of the horoscope a screen works with, below the title of the screen.
/// Without an explicit <see cref="ChartName"/>, the name of the selected chart in the session is used.
/// In result screens (<see cref="ShowConfig"/>) the most important calculation settings are shown below the name.
/// The control collapses when there is nothing to show.
/// </summary>
public partial class ChartNameHeader : UserControl
{
    public static readonly DependencyProperty ChartNameProperty = DependencyProperty.Register(
        nameof(ChartName), typeof(string), typeof(ChartNameHeader),
        new PropertyMetadata(null, (d, _) => ((ChartNameHeader)d).UpdateTexts()));

    /// <summary>Optional explicit name; null uses the selected chart in the session.</summary>
    public string? ChartName
    {
        get => (string?)GetValue(ChartNameProperty);
        set => SetValue(ChartNameProperty, value);
    }

    public static readonly DependencyProperty ShowConfigProperty = DependencyProperty.Register(
        nameof(ShowConfig), typeof(bool), typeof(ChartNameHeader),
        new PropertyMetadata(false, (d, _) => ((ChartNameHeader)d).UpdateTexts()));

    /// <summary>Shows the calculation settings below the name; for result screens.</summary>
    public bool ShowConfig
    {
        get => (bool)GetValue(ShowConfigProperty);
        set => SetValue(ShowConfigProperty, value);
    }

    public static readonly DependencyProperty ConfigsProperty = DependencyProperty.Register(
        nameof(Configs), typeof(IReadOnlyList<CalculationConfig>), typeof(ChartNameHeader),
        new PropertyMetadata(null, (d, _) => ((ChartNameHeader)d).UpdateTexts()));

    /// <summary>The settings to show; null uses the settings the selected chart was calculated with.</summary>
    public IReadOnlyList<CalculationConfig>? Configs
    {
        get => (IReadOnlyList<CalculationConfig>?)GetValue(ConfigsProperty);
        set => SetValue(ConfigsProperty, value);
    }

    public static readonly DependencyProperty HouseSystemProperty = DependencyProperty.Register(
        nameof(HouseSystem), typeof(HouseSystems?), typeof(ChartNameHeader),
        new PropertyMetadata(null, (d, _) => ((ChartNameHeader)d).UpdateTexts()));

    /// <summary>House system selected in the screen itself; null uses the one of the settings.</summary>
    public HouseSystems? HouseSystem
    {
        get => (HouseSystems?)GetValue(HouseSystemProperty);
        set => SetValue(HouseSystemProperty, value);
    }

    public static readonly DependencyProperty BasisProperty = DependencyProperty.Register(
        nameof(Basis), typeof(ChartConfigBasis), typeof(ChartNameHeader),
        new PropertyMetadata(ChartConfigBasis.Configured, (d, _) => ((ChartNameHeader)d).UpdateTexts()));

    /// <summary>Which settings the screen really uses.</summary>
    public ChartConfigBasis Basis
    {
        get => (ChartConfigBasis)GetValue(BasisProperty);
        set => SetValue(BasisProperty, value);
    }

    private readonly IChartSession? _chartSession;
    private readonly IRosetta? _rosetta;

    public ChartNameHeader()
    {
        InitializeComponent();
        if (!DesignerProperties.GetIsInDesignMode(this))
        {
            var services = (Application.Current as App)?.Services;
            _chartSession = services?.GetService<IChartSession>();
            _rosetta      = services?.GetService<IRosetta>();
        }
        Loaded   += (_, _) => { if (_chartSession != null) _chartSession.PropertyChanged += OnSessionChanged; UpdateTexts(); };
        Unloaded += (_, _) => { if (_chartSession != null) _chartSession.PropertyChanged -= OnSessionChanged; };
        UpdateTexts();
    }

    private void OnSessionChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(IChartSession.Selected) or nameof(IChartSession.SelectedChart) or null or "")) return;
        if (Dispatcher.CheckAccess()) UpdateTexts();
        else Dispatcher.BeginInvoke(new System.Action(UpdateTexts));
    }

    private void UpdateTexts()
    {
        if (NameText == null || ConfigText == null) return;
        var name = (ChartName ?? _chartSession?.Selected?.Name ?? string.Empty).Trim();
        var config = ConfigSummary();
        NameText.Text = name;
        NameText.Visibility = name.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        ConfigText.Text = config;
        ConfigText.Visibility = config.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        Visibility = name.Length == 0 && config.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private string ConfigSummary()
    {
        if (!ShowConfig || _rosetta == null) return string.Empty;
        var configs = Configs ?? (_chartSession?.Selected?.Chart?.CalculationConfig is { } config ? [config] : []);
        return ChartConfigSummary.Text(_rosetta, configs, HouseSystem, Basis);
    }
}
