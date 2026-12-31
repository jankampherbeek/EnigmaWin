// DefaultLocation.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

namespace EnigmaWin.Sources.Features.Settings;

/// <summary>
/// A location that is used for the chart of the current moment when the actual location of the device is not
/// available, and as the residence for the solar return.
/// Coordinates in decimal degrees: north and east are positive.
/// </summary>
public sealed record DefaultLocation(string Name, double Latitude, double Longitude);
