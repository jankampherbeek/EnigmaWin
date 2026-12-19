// SolarReturnConfig.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

namespace EnigmaWin.Sources.Features.Config;

public enum SolarMethods
{
    TropicalParallax    = 0,
    TropicalNoParallax  = 1,
    SiderealParallax    = 2,
    SiderealNoParallax  = 3
}

/// <summary>Default location for a solar return. Value 1 (formerly 'relocate birthday', identical to the birth
/// location) is no longer used; a stored configuration with that value is handled as Birth.</summary>
public enum SolarLocations
{
    Birth              = 0,
    RelocateResidence  = 2
}

public static class SolarMethodsExtensions
{
    public static string LocalizedName(this SolarMethods m) => m switch
    {
        SolarMethods.TropicalParallax   => "enum.solarmethod.tropicalparallax",
        SolarMethods.TropicalNoParallax => "enum.solarmethod.tropicalnoparallax",
        SolarMethods.SiderealParallax   => "enum.solarmethod.siderealparallax",
        SolarMethods.SiderealNoParallax => "enum.solarmethod.siderealnoparallax",
        _                               => string.Empty
    };

    /// <summary>True for a sidereal return (Fagan ayanamsha).</summary>
    public static bool IsSidereal(this SolarMethods m) =>
        m is SolarMethods.SiderealParallax or SolarMethods.SiderealNoParallax;

    /// <summary>True when the return is searched with the topocentric Sun (corrected for parallax).</summary>
    public static bool UsesParallax(this SolarMethods m) =>
        m is SolarMethods.TropicalParallax or SolarMethods.SiderealParallax;
}

public static class SolarLocationsExtensions
{
    public static string LocalizedName(this SolarLocations l) => l switch
    {
        SolarLocations.Birth             => "enum.solarlocation.birth",
        SolarLocations.RelocateResidence => "enum.solarlocation.relocateresidence",
        _                                => string.Empty
    };
}

/// <summary>Configuration for solar returns.</summary>
public readonly record struct SolarReturnConfig(
    double Orb,
    SolarMethods Method,
    SolarLocations Location)
{
    public static SolarReturnConfig Default => new(
        Orb: 1.0,
        SolarMethods.TropicalParallax,
        SolarLocations.Birth);
}
