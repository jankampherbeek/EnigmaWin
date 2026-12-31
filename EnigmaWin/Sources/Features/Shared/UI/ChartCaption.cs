// ChartCaption.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Collections.Generic;
using System.Windows;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using Microsoft.Extensions.DependencyInjection;

namespace EnigmaWin.Sources.Features.Shared.UI;

/// <summary>Name of the horoscope and the most important calculation settings, as shown in exported images and PDFs.</summary>
public sealed record ChartCaption(string Name, string Config)
{
    public static readonly ChartCaption Empty = new(string.Empty, string.Empty);

    /// <summary>Caption for the selected chart in the session.</summary>
    /// <param name="houseSystem">House system selected in the screen itself; null uses the one of the chart.</param>
    /// <param name="basis">Settings that the calculation always uses, regardless of the configuration.</param>
    public static ChartCaption FromSession(
        HouseSystems? houseSystem = null, ChartConfigBasis basis = ChartConfigBasis.Configured)
    {
        var services = (Application.Current as App)?.Services;
        if (services?.GetService<IChartSession>()?.Selected is not { } selected) return Empty;
        IReadOnlyList<CalculationConfig> configs = selected.Chart?.CalculationConfig is { } config ? [config] : [];
        return new ChartCaption(selected.Name.Trim(),
            ChartConfigSummary.Text(services.GetRequiredService<IRosetta>(), configs, houseSystem, basis));
    }

    /// <summary>Caption for explicitly given charts, as in synastry.</summary>
    public static ChartCaption For(string names, IReadOnlyList<CalculationConfig> configs)
    {
        var rosetta = (Application.Current as App)?.Services.GetService<IRosetta>();
        return new ChartCaption(names, rosetta is null ? string.Empty : ChartConfigSummary.Text(rosetta, configs));
    }
}
