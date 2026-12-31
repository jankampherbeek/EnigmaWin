// DefaultLocationTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.IO;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Settings;
using EnigmaWin.Sources.Features.Settings.UI;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWintest.Features.Settings;

/// <summary>Tests for the default location: storage, migration from the configuration and the Settings window.</summary>
[TestFixture]
public class DefaultLocationTests
{
    private static readonly CalculationConfig ConfigWithHome =
        CalculationConfig.Default with { HomeLatitude = 52.5, HomeLongitude = 6.75, HomeLocationName = "Enschede" };

    private string _root = string.Empty;
    private FileLocations Locations => new(Path.Combine(_root, "settings.json"));

    [SetUp]
    public void SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "EnigmaWinTest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
    }

    [TearDown]
    public void TearDown() => Directory.Delete(_root, recursive: true);

    private SettingsViewModel ViewModel() => new(new FakeRosetta(), Locations);

    [Test]
    public void LocationIsPersistedAndKeepsOtherSettings()
    {
        Locations.SetLanguage("nl");
        Assert.That(Locations.DefaultLocation, Is.Null);

        Locations.SetDefaultLocation(new DefaultLocation("Paris", 48.5, 2.25));

        Assert.That(Locations.DefaultLocation, Is.EqualTo(new DefaultLocation("Paris", 48.5, 2.25)));
        Assert.That(Locations.Language, Is.EqualTo("nl"));
    }

    [Test]
    public void HomeLocationFromConfigurationIsTakenOver()
    {
        Locations.MigrateHomeLocation(CalculationConfig.Default);
        Assert.That(Locations.DefaultLocation, Is.Null);

        Locations.MigrateHomeLocation(ConfigWithHome);
        Assert.That(Locations.DefaultLocation, Is.EqualTo(new DefaultLocation("Enschede", 52.5, 6.75)));
    }

    [Test]
    public void HomeLocationDoesNotReplaceALocationThatWasSetOrRemoved()
    {
        Locations.SetDefaultLocation(new DefaultLocation("Paris", 48.5, 2.25));
        Locations.MigrateHomeLocation(ConfigWithHome);
        Assert.That(Locations.DefaultLocation!.Name, Is.EqualTo("Paris"));

        Locations.SetDefaultLocation(null);
        Locations.MigrateHomeLocation(ConfigWithHome);
        Assert.That(Locations.DefaultLocation, Is.Null);
    }

    [Test]
    public void ViewModelStoresCompleteLocation()
    {
        var vm = ViewModel();
        Assert.That(vm.HasDefaultLocation, Is.False);

        vm.LocationName = "Quito";
        Assert.That(vm.LocationErrorText, Is.EqualTo(SettingsKeys.ErrorLocationIncomplete));
        vm.LongitudeDegrees = 78;
        vm.LongitudeMinutes = 30;
        vm.LongitudeDirection = vm.LongitudeDirectionValues.First(d => d.Value == LongitudeHemisphere.West);
        Assert.That(Locations.DefaultLocation, Is.Null);
        vm.LatitudeDegrees = 0;
        vm.LatitudeMinutes = 15;
        vm.LatitudeDirection = vm.LatitudeDirectionValues.First(d => d.Value == LatitudeHemisphere.South);

        Assert.That(vm.HasLocationError, Is.False);
        Assert.That(Locations.DefaultLocation, Is.EqualTo(new DefaultLocation("Quito", -0.25, -78.5)));

        var reloaded = ViewModel();
        Assert.Multiple(() =>
        {
            Assert.That(reloaded.LocationName, Is.EqualTo("Quito"));
            Assert.That(reloaded.LongitudeDegrees, Is.EqualTo(78));
            Assert.That(reloaded.LongitudeMinutes, Is.EqualTo(30));
            Assert.That(reloaded.LongitudeDirection.Value, Is.EqualTo(LongitudeHemisphere.West));
            Assert.That(reloaded.LatitudeDirection.Value, Is.EqualTo(LatitudeHemisphere.South));
        });
    }

    [Test]
    public void ViewModelRejectsInvalidLocationAndCanClear()
    {
        Locations.SetDefaultLocation(new DefaultLocation("Paris", 48.5, 2.25));
        var vm = ViewModel();

        vm.LongitudeDegrees = 180;
        Assert.That(vm.LocationErrorText, Is.EqualTo(SettingsKeys.ErrorLocationInvalid));
        Assert.That(Locations.DefaultLocation!.Longitude, Is.EqualTo(2.25));

        vm.ClearDefaultLocationCommand.Execute(null);
        Assert.That(vm.HasDefaultLocation, Is.False);
        Assert.That(vm.HasLocationError, Is.False);
        Assert.That(Locations.DefaultLocation, Is.Null);
    }

    private sealed class FakeRosetta : IRosetta
    {
        public void SetLanguage(string language) { }
        public string GetLanguage() => "en";
        public string GetText(RbFile file, string key) => key;
    }
}
