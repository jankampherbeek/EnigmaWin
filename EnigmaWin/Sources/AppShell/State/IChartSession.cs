// IChartSession.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Collections.Generic;
using System.ComponentModel;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Config;

namespace EnigmaWin.Sources.AppShell.State;

public interface IChartSession : INotifyPropertyChanged
{
    IReadOnlyList<NamedChart> Charts { get; }
    NamedChart? Selected { get; }
    FullChart? SelectedChart { get; }
    Horoscope? EditingHoroscope { get; set; }
    NamedChart? EditingNamedChart { get; set; }

    void Add(string name, FullChart chart, double latitude, double longitude, double height);
    void Select(NamedChart namedChart);
    void Replace(NamedChart old, string newName, FullChart newChart);
    void Remove(NamedChart namedChart);
    void RemoveByName(string name);
    void Clear();

    /// <summary>
    /// Recalculates all charts in the session with the given factors and calculation settings,
    /// keeping each chart's identity, name and location. Used after the active configuration changes.
    /// </summary>
    void RecalculateAll(IReadOnlyList<Factors> factorsToUse, CalculationConfig calculationConfig);
}
