// HoroscopeSaveData.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

namespace EnigmaWin.Sources.Domain;

/// <summary>
/// The data needed to store a session chart in the database as a horoscope, for a chart that was calculated
/// but not saved. <paramref name="DateTime"/>.HoroscopeId refers to <paramref name="Horoscope"/>.Id.
/// </summary>
public sealed record HoroscopeSaveData(Horoscope Horoscope, HoroscopeDateTime DateTime);
