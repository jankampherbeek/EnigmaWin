// NamedChart.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;

namespace EnigmaWin.Sources.Domain;

/// <param name="HoroscopeId">Id of the stored horoscope this chart was calculated from; null when the chart is not stored.</param>
/// <param name="SaveData">Data to store the chart later on, for a chart that was calculated but not saved.</param>
/// <param name="TimeZoneOffsetHours">Offset of the local time from UT in decimal hours, daylight saving time included
/// (e.g. 2.0 for +02:00, -5.5 for -05:30).</param>
/// <param name="Gregorian">True when the date was entered in the Gregorian calendar, false for the Julian calendar.</param>
public sealed record NamedChart(Guid Id, string Name, FullChart Chart, double Latitude, double Longitude, double Height,
                                Guid? HoroscopeId = null, HoroscopeSaveData? SaveData = null, double TimeZoneOffsetHours = 0.0,
                                bool Gregorian = true);
