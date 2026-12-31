// SettingsViewModel.Location.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EnigmaWin.Sources.Features.ImportExport.Shared;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Shared.I18n;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWin.Sources.Features.Shared.Validation;
using Serilog;

namespace EnigmaWin.Sources.Features.Settings.UI;

/// <summary>
/// The default location in the Settings window. Changes are stored immediately; when both degree fields are
/// empty the setting is removed.
/// </summary>
public partial class SettingsViewModel
{
    [ObservableProperty] private string _locationName = string.Empty;
    [ObservableProperty] private int? _longitudeDegrees;
    [ObservableProperty] private int? _longitudeMinutes;
    [ObservableProperty] private int? _longitudeSeconds;
    [ObservableProperty] private int? _latitudeDegrees;
    [ObservableProperty] private int? _latitudeMinutes;
    [ObservableProperty] private int? _latitudeSeconds;
    [ObservableProperty] private DisplayItem<LongitudeHemisphere> _longitudeDirection = null!;
    [ObservableProperty] private DisplayItem<LatitudeHemisphere>  _latitudeDirection  = null!;

    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasLocationError))]
    private string _locationErrorText = string.Empty;

    private bool _isLoadingLocation;

    public bool HasLocationError   => !string.IsNullOrEmpty(LocationErrorText);
    public bool HasDefaultLocation => LongitudeDegrees is not null || LatitudeDegrees is not null
                                      || !string.IsNullOrEmpty(LocationName);

    public IReadOnlyList<int> LongitudeDegreeValues { get; } = Enumerable.Range(0, 181).ToList();
    public IReadOnlyList<int> LatitudeDegreeValues  { get; } = Enumerable.Range(0, 90).ToList();
    public IReadOnlyList<int> MinuteSecondValues    { get; } = Enumerable.Range(0, 60).ToList();
    public IReadOnlyList<DisplayItem<LongitudeHemisphere>> LongitudeDirectionValues { get; private set; } = [];
    public IReadOnlyList<DisplayItem<LatitudeHemisphere>>  LatitudeDirectionValues  { get; private set; } = [];

    public string LabelSectionLocation     => T(SettingsKeys.SectionLocation);
    public string LabelLocationName        => T(SettingsKeys.LocationName);
    public string LabelLongitude           => T(SettingsKeys.LocationLongitude);
    public string LabelLatitude            => T(SettingsKeys.LocationLatitude);
    public string LabelLongitudeHemisphere => T(SettingsKeys.LongitudeHemisphere);
    public string LabelLatitudeHemisphere  => T(SettingsKeys.LatitudeHemisphere);
    public string LabelLocationHelp        => T(SettingsKeys.LocationHelp);

    partial void OnLocationNameChanged(string value)        => StoreLocation();
    partial void OnLongitudeDegreesChanged(int? value)      => StoreLocation();
    partial void OnLongitudeMinutesChanged(int? value)      => StoreLocation();
    partial void OnLongitudeSecondsChanged(int? value)      => StoreLocation();
    partial void OnLatitudeDegreesChanged(int? value)       => StoreLocation();
    partial void OnLatitudeMinutesChanged(int? value)       => StoreLocation();
    partial void OnLatitudeSecondsChanged(int? value)       => StoreLocation();
    partial void OnLongitudeDirectionChanged(DisplayItem<LongitudeHemisphere> value) => StoreLocation();
    partial void OnLatitudeDirectionChanged(DisplayItem<LatitudeHemisphere> value)   => StoreLocation();

    private void InitializeLocation()
    {
        LongitudeDirectionValues = DisplayItems.All<LongitudeHemisphere>(
            h => _rosetta.GetText(RbFile.Localizable, EnumKeySelector.Key(h)));
        LatitudeDirectionValues = DisplayItems.All<LatitudeHemisphere>(
            h => _rosetta.GetText(RbFile.Localizable, EnumKeySelector.Key(h)));
        FillLocation(_fileLocations.DefaultLocation);
    }

    private void FillLocation(DefaultLocation? location)
    {
        _isLoadingLocation = true;
        LocationName = location?.Name ?? string.Empty;
        (LongitudeDegrees, LongitudeMinutes, LongitudeSeconds) = ToDms(location?.Longitude);
        (LatitudeDegrees, LatitudeMinutes, LatitudeSeconds)    = ToDms(location?.Latitude);
        LongitudeDirection = LongitudeDirectionValues.First(
            d => d.Value == (location?.Longitude < 0 ? LongitudeHemisphere.West : LongitudeHemisphere.East));
        LatitudeDirection = LatitudeDirectionValues.First(
            d => d.Value == (location?.Latitude < 0 ? LatitudeHemisphere.South : LatitudeHemisphere.North));
        _isLoadingLocation = false;
        LocationErrorText = string.Empty;
        OnPropertyChanged(nameof(HasDefaultLocation));
    }

    private void StoreLocation()
    {
        if (_isLoadingLocation) return;
        OnPropertyChanged(nameof(HasDefaultLocation));

        if (LongitudeDegrees is null && LatitudeDegrees is null)
        {
            if (SaveLocation(null))
                LocationErrorText = string.IsNullOrWhiteSpace(LocationName) ? string.Empty : T(SettingsKeys.ErrorLocationIncomplete);
            return;
        }
        if (LongitudeDegrees is not { } lonDegrees || LatitudeDegrees is not { } latDegrees)
        {
            LocationErrorText = T(SettingsKeys.ErrorLocationIncomplete);
            return;
        }
        var longitude = ToDecimal(lonDegrees, LongitudeMinutes, LongitudeSeconds, LongitudeDirection.Value == LongitudeHemisphere.West);
        var latitude  = ToDecimal(latDegrees, LatitudeMinutes, LatitudeSeconds, LatitudeDirection.Value == LatitudeHemisphere.South);
        if (!CoordinateValidation.ValidateLongitude(longitude) || !CoordinateValidation.ValidateLatitude(latitude))
        {
            LocationErrorText = T(SettingsKeys.ErrorLocationInvalid);
            return;
        }
        if (SaveLocation(new DefaultLocation(LocationName.Trim(), latitude, longitude)))
            LocationErrorText = string.Empty;
    }

    [RelayCommand]
    private void ClearDefaultLocation()
    {
        if (SaveLocation(null)) FillLocation(null);
    }

    private bool SaveLocation(DefaultLocation? location)
    {
        try
        {
            _fileLocations.SetDefaultLocation(location);
            return true;
        }
        catch (IOException ex)
        {
            Log.Error(ex, "SettingsViewModel: could not store the default location");
            LocationErrorText = T(SettingsKeys.ErrorLocationStore);
            return false;
        }
    }

    private static double ToDecimal(int degrees, int? minutes, int? seconds, bool negative)
    {
        var value = degrees + (minutes ?? 0) / 60.0 + (seconds ?? 0) / 3600.0;
        return negative ? -value : value;
    }

    private static (int? Degrees, int? Minutes, int? Seconds) ToDms(double? value)
    {
        if (value is not { } number) return (null, null, null);
        var (degrees, minutes, seconds, _) = GeoCoordinateConversion.Components(number);
        return (degrees, minutes, seconds);
    }
}
