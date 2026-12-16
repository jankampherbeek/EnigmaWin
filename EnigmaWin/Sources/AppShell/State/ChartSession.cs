// ChartSession.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;

namespace EnigmaWin.Sources.AppShell.State;

public sealed partial class ChartSession : ObservableObject, IChartSession
{
    private readonly ObservableCollection<NamedChart> _charts = [];

    public IReadOnlyList<NamedChart> Charts => _charts;

    [ObservableProperty]
    private NamedChart? _selected;

    [ObservableProperty]
    private Horoscope? _editingHoroscope;

    [ObservableProperty]
    private NamedChart? _editingNamedChart;

    public FullChart? SelectedChart => Selected?.Chart;

    public void Add(string name, FullChart chart, double latitude, double longitude, double height, Guid? horoscopeId = null,
                    HoroscopeSaveData? saveData = null, double timeZoneOffsetHours = 0.0, bool gregorian = true)
    {
        var named = new NamedChart(Guid.NewGuid(), name, chart, latitude, longitude, height, horoscopeId, saveData,
                                   timeZoneOffsetHours, gregorian);
        _charts.Add(named);
        OnPropertyChanged(nameof(Charts));
        Selected = named;
    }

    public void Select(NamedChart namedChart)
    {
        Selected = namedChart;
    }

    public void Replace(NamedChart old, string newName, FullChart newChart, double latitude, double longitude, double height,
                        Guid? horoscopeId = null, double? timeZoneOffsetHours = null, bool? gregorian = null)
    {
        var index = _charts.IndexOf(old);
        if (index < 0) return;

        var updated = old with
        {
            Name        = newName,
            Chart       = newChart,
            Latitude    = latitude,
            Longitude   = longitude,
            Height      = height,
            HoroscopeId = horoscopeId ?? old.HoroscopeId,
            TimeZoneOffsetHours = timeZoneOffsetHours ?? old.TimeZoneOffsetHours,
            Gregorian   = gregorian ?? old.Gregorian
        };
        _charts[index] = updated;
        OnPropertyChanged(nameof(Charts));
        if (Selected == old)
            Selected = updated;
    }

    public void Remove(NamedChart namedChart)
    {
        var toRemove = _charts
            .Where(c => c.Id == namedChart.Id
                        || (namedChart.HoroscopeId is not null && c.HoroscopeId == namedChart.HoroscopeId))
            .ToList();
        foreach (var chart in toRemove)
            _charts.Remove(chart);
        OnPropertyChanged(nameof(Charts));
        if (Selected is not null && !_charts.Contains(Selected))
            Selected = _charts.LastOrDefault();
    }

    public void RemoveByName(string name)
    {
        var toRemove = _charts.Where(c => c.Name == name).ToList();
        foreach (var chart in toRemove)
            _charts.Remove(chart);
        OnPropertyChanged(nameof(Charts));
        if (Selected is not null && !_charts.Contains(Selected))
            Selected = _charts.LastOrDefault();
    }

    public void MarkStored(NamedChart namedChart, Guid horoscopeId)
    {
        var index = -1;
        for (var i = 0; i < _charts.Count; i++)
            if (_charts[i].Id == namedChart.Id) { index = i; break; }
        if (index < 0) return;

        var current = _charts[index];
        var updated = current with { HoroscopeId = horoscopeId, SaveData = null };
        _charts[index] = updated;
        OnPropertyChanged(nameof(Charts));
        if (Selected?.Id == current.Id)
            Selected = updated;
    }

    public void Clear()
    {
        _charts.Clear();
        OnPropertyChanged(nameof(Charts));
        Selected = null;
    }

    public void RecalculateAll(IReadOnlyList<Factors> factorsToUse, CalculationConfig calculationConfig)
    {
        if (_charts.Count == 0) return;
        var selectedId = Selected?.Id;
        for (var i = 0; i < _charts.Count; i++)
        {
            var named = _charts[i];
            var request = new CalcRequest(
                julianDay:    named.Chart.JulianDay,
                factorsToUse: factorsToUse.ToList(),
                houseSystem:  calculationConfig.HouseSystem.SeId(),
                seFlags:      258,
                latitude:     named.Latitude,
                longitude:    named.Longitude,
                height:       named.Height,
                configData:   calculationConfig);
            _charts[i] = named with { Chart = AstronCalcOrchestrator.PerformCalculation(request) };
        }
        OnPropertyChanged(nameof(Charts));
        Selected = selectedId is null ? null : _charts.FirstOrDefault(c => c.Id == selectedId);
    }

    partial void OnSelectedChanged(NamedChart? value)
    {
        OnPropertyChanged(nameof(SelectedChart));
    }
}
