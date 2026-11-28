// ChartNameHeader.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using EnigmaWin.Sources.AppShell.State;
using Microsoft.Extensions.DependencyInjection;

namespace EnigmaWin.Sources.Features.Shared.UI;

/// <summary>
/// Shows the name of the horoscope a screen works with, below the title of the screen.
/// Without an explicit <see cref="ChartName"/>, the name of the selected chart in the session is used.
/// The control collapses when there is no name.
/// </summary>
public partial class ChartNameHeader : UserControl
{
    public static readonly DependencyProperty ChartNameProperty = DependencyProperty.Register(
        nameof(ChartName), typeof(string), typeof(ChartNameHeader),
        new PropertyMetadata(null, (d, _) => ((ChartNameHeader)d).UpdateName()));

    /// <summary>Optional explicit name; null uses the selected chart in the session.</summary>
    public string? ChartName
    {
        get => (string?)GetValue(ChartNameProperty);
        set => SetValue(ChartNameProperty, value);
    }

    private readonly IChartSession? _chartSession;

    public ChartNameHeader()
    {
        InitializeComponent();
        if (!DesignerProperties.GetIsInDesignMode(this))
            _chartSession = (Application.Current as App)?.Services.GetService<IChartSession>();
        Loaded   += (_, _) => { if (_chartSession != null) _chartSession.PropertyChanged += OnSessionChanged; UpdateName(); };
        Unloaded += (_, _) => { if (_chartSession != null) _chartSession.PropertyChanged -= OnSessionChanged; };
        UpdateName();
    }

    private void OnSessionChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(IChartSession.Selected) or nameof(IChartSession.SelectedChart) or null or "")) return;
        if (Dispatcher.CheckAccess()) UpdateName();
        else Dispatcher.BeginInvoke(new System.Action(UpdateName));
    }

    private void UpdateName()
    {
        if (NameText == null) return;
        var name = (ChartName ?? _chartSession?.Selected?.Name ?? string.Empty).Trim();
        NameText.Text = name;
        Visibility = name.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }
}
