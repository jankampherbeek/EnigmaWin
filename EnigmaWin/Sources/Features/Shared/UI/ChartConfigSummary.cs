// ChartConfigSummary.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Collections.Generic;
using System.Linq;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWin.Sources.Features.Shared.UI;

/// <summary>Settings that a result screen really uses.</summary>
public enum ChartConfigBasis
{
    /// <summary>As in the configuration.</summary>
    Configured,
    /// <summary>Always geocentric and without oblique longitude, in the zodiac of the configuration.</summary>
    Geocentric,
    /// <summary>Always geocentric, tropical and without oblique longitude.</summary>
    TropicalGeocentric
}

/// <summary>The most important calculation settings as one line of text, for the result screens: house system, observer
/// position, zodiac (with the ayanamsha if sidereal) and, only if selected, oblique longitude.</summary>
public static class ChartConfigSummary
{
    public const string Separator = " \u00b7 ";

    /// <param name="houseSystem">House system selected in the screen itself; null uses the one of the configuration.</param>
    public static string Text(IRosetta rosetta, CalculationConfig config, HouseSystems? houseSystem = null,
        ChartConfigBasis basis = ChartConfigBasis.Configured)
    {
        var configured = basis == ChartConfigBasis.Configured;
        var houses     = houseSystem ?? config.HouseSystem;
        var observer   = configured ? config.ObserverPosition : ObserverPositions.Geocentric;
        var projection = configured ? config.ProjectionType : ProjectionTypes.TwoDimensional;
        var ayanamsha  = basis == ChartConfigBasis.TropicalGeocentric ? Ayanamshas.Tropical : config.Ayanamsha;

        List<string> parts =
        [
            houses == HouseSystems.NoHouses
                ? T(houses.LocalizedName())
                : string.Format(T("shared.config.houses"), T(houses.LocalizedName())),
            T(observer.LocalizedName()),
            ayanamsha == Ayanamshas.Tropical
                ? T("shared.config.tropical")
                : string.Format(T("shared.config.sidereal"), T(ayanamsha.LocalizedName()))
        ];
        if (projection == ProjectionTypes.ObliqueLongitude) parts.Add(T(projection.LocalizedName()));
        return string.Join(Separator, parts);

        string T(string key) => rosetta.GetText(RbFile.Localizable, key);
    }

    /// <summary>Text for several charts: one line for each different set of settings.</summary>
    public static string Text(IRosetta rosetta, IEnumerable<CalculationConfig> configs, HouseSystems? houseSystem = null,
        ChartConfigBasis basis = ChartConfigBasis.Configured) =>
        string.Join("\n", configs.Select(c => Text(rosetta, c, houseSystem, basis)).Distinct());
}
