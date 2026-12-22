// AppLanguageTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.IO;
using EnigmaWin.Sources.Features.Settings;
using EnigmaWin.Sources.Features.Settings.UI;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWintest.Features.Settings;

/// <summary>Tests for the choice of the language: AppLanguage, FileLocations.Language and SettingsViewModel.</summary>
[TestFixture]
public class AppLanguageTests
{
    private string _root = string.Empty;
    private string SettingsPath => Path.Combine(_root, "settings.json");

    [SetUp]
    public void SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "EnigmaWinTest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
    }

    [TearDown]
    public void TearDown() => Directory.Delete(_root, recursive: true);

    [TestCase(null, "nl", "nl")]
    [TestCase(null, "es", "en")]
    [TestCase("fr", "nl", "fr")]
    [TestCase("fr", "es", "fr")]
    [TestCase("es", "de", "de")]
    [TestCase("", "de", "de")]
    public void TestResolve(string? chosen, string system, string expected) =>
        Assert.That(AppLanguage.Resolve(chosen, system), Is.EqualTo(expected));

    [Test]
    public void TestSettingsFileWithoutLanguageFollowsSystem()
    {
        File.WriteAllText(SettingsPath, """{ "DefaultResearchFolder": null, "LogFolder": null }""");
        Assert.That(new FileLocations(SettingsPath).Language, Is.Null);
    }

    [Test]
    public void TestLanguageIsPersistedAndKeepsOtherSettings()
    {
        var locations = new FileLocations(SettingsPath);
        locations.SetDefaultResearchFolder(_root);
        locations.SetLanguage("de");

        var reloaded = new FileLocations(SettingsPath);
        Assert.That(reloaded.Language, Is.EqualTo("de"));
        Assert.That(reloaded.DefaultResearchFolder, Is.EqualTo(_root));

        reloaded.SetLanguage(null);
        Assert.That(new FileLocations(SettingsPath).Language, Is.Null);
    }

    [Test]
    public void TestViewModelStoresChoiceAndAsksForRestart()
    {
        var locations = new FileLocations(SettingsPath);
        locations.SetLanguage("en");
        var vm = new SettingsViewModel(new FakeRosetta("en"), locations);
        Assert.That(vm.SelectedLanguage.Code, Is.EqualTo("en"));
        Assert.That(vm.NeedsRestart, Is.False);

        vm.SelectedLanguage = vm.Languages[2];
        Assert.That(new FileLocations(SettingsPath).Language, Is.EqualTo("nl"));
        Assert.That(vm.NeedsRestart, Is.True);

        vm.SelectedLanguage = vm.Languages[1];
        Assert.That(vm.NeedsRestart, Is.False);
    }

    [Test]
    public void TestViewModelSelectsSystemLanguageWhenNothingIsStored()
    {
        var vm = new SettingsViewModel(new FakeRosetta("en"), new FileLocations(SettingsPath));
        Assert.That(vm.SelectedLanguage.Code, Is.Null);
    }

    private sealed class FakeRosetta(string language) : IRosetta
    {
        public void SetLanguage(string newLanguage) { }
        public string GetLanguage() => language;
        public string GetText(RbFile file, string key) => key;
    }
}
