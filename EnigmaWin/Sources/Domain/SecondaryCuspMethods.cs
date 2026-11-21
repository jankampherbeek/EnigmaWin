// SecondaryCuspMethods.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

namespace EnigmaWin.Sources.Domain;

/// <summary>Methods to calculate progressed house cusps for secondary directions.</summary>
public enum SecondaryCuspMethods
{
    /// <summary>No progressed cusps.</summary>
    None      = 0,
    /// <summary>MC progressed in right ascension with the Naibod key.</summary>
    Naibod    = 1,
    /// <summary>MC progressed in longitude with the secondary solar arc.</summary>
    SolarArc  = 2,
    /// <summary>Cusps for the secondary moment at the birth location (more than 360 degrees per year).</summary>
    Quotidian = 3
}

/// <summary>Extension methods for the SecondaryCuspMethods enum.</summary>
public static class SecondaryCuspMethodsExtensions
{
    /// <summary>Localized name key for this cusp method.</summary>
    public static string LocalizedName(this SecondaryCuspMethods method)
    {
        return method switch
        {
            SecondaryCuspMethods.None      => "enum.secondarycuspmethod.none",
            SecondaryCuspMethods.Naibod    => "enum.secondarycuspmethod.naibod",
            SecondaryCuspMethods.SolarArc  => "enum.secondarycuspmethod.solararc",
            SecondaryCuspMethods.Quotidian => "enum.secondarycuspmethod.quotidian",
            _ => string.Empty
        };
    }
}
