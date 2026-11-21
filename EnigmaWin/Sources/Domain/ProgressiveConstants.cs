// ProgressiveConstants.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

namespace EnigmaWin.Sources.Domain;

/// <summary>Constants that are shared by the progressive techniques (secondary, symbolic and primary directions,
/// solar returns, prenatal charts).</summary>
public static class ProgressiveConstants
{
    /// <summary>Length of the tropical year in days.</summary>
    public const double TropicalYear = 365.242199074;

    /// <summary>Naibod key: the mean daily motion of the Sun in degrees, used as yearly arc in right ascension.</summary>
    public const double Naibod = 0.985647358006;
}
