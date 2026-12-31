// CalculationConfig.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Domain;

namespace EnigmaWin.Sources.Features.Config;

/// <summary>Configuration for astrological calculation settings.</summary>
/// <remarks>The home location is no longer used: it is only read to take it over as the default location in the
/// settings, see <see cref="EnigmaWin.Sources.Features.Settings.FileLocations.MigrateHomeLocation"/>.</remarks>
public readonly record struct CalculationConfig(
    HouseSystems HouseSystem,
    Ayanamshas Ayanamsha,
    ObserverPositions ObserverPosition,
    ProjectionTypes ProjectionType,
    LunarNodeTypes LunarNodeType,
    LotsTypes LotsType,
    int StationaryPercentage = 10,
    int SlowPercentage = 20,
    double HomeLatitude = 0.0,
    double HomeLongitude = 0.0,
    string HomeLocationName = "")
{
    /// <summary>Default configuration (Placidus, Tropical, Geocentric, etc.).</summary>
    public static CalculationConfig Default => new(
        HouseSystems.Placidus,
        Ayanamshas.Tropical,
        ObserverPositions.Geocentric,
        ProjectionTypes.TwoDimensional,
        LunarNodeTypes.MeanNode,
        LotsTypes.Sect,
        StationaryPercentage: 10,
        SlowPercentage: 20,
        HomeLatitude: 0.0,
        HomeLongitude: 0.0,
        HomeLocationName: "");
}
