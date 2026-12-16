// IChartSession.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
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

    void Add(string name, FullChart chart, double latitude, double longitude, double height, Guid? horoscopeId = null,
             HoroscopeSaveData? saveData = null, double timeZoneOffsetHours = 0.0, bool gregorian = true);
    void Select(NamedChart namedChart);
    /// <summary>
    /// Replaces a session chart with recalculated content (e.g. after editing), keeping its identity.
    /// The location is updated too, so later recalculations use the edited location.
    /// The offset from UT and the calendar are kept when timeZoneOffsetHours or gregorian is null.
    /// </summary>
    void Replace(NamedChart old, string newName, FullChart newChart, double latitude, double longitude, double height,
                 Guid? horoscopeId = null, double? timeZoneOffsetHours = null, bool? gregorian = null);
    /// <summary>
    /// Removes the chart from the session, together with any other session charts
    /// that were calculated from the same stored horoscope.
    /// </summary>
    void Remove(NamedChart namedChart);
    void RemoveByName(string name);
    /// <summary>Marks a session chart as stored in the database, keeping its identity.</summary>
    void MarkStored(NamedChart namedChart, Guid horoscopeId);
    void Clear();

    /// <summary>
    /// Recalculates all charts in the session with the given factors and calculation settings,
    /// keeping each chart's identity, name and location. Used after the active configuration changes.
    /// </summary>
    void RecalculateAll(IReadOnlyList<Factors> factorsToUse, CalculationConfig calculationConfig);
}
