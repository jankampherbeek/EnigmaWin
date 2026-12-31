// FileLocations.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.IO;
using System.Text.Json;
using EnigmaWin.Sources.Features.Config;

namespace EnigmaWin.Sources.Features.Settings;

/// <summary>
/// Settings for this computer: the default folder for research projects, the folder for the log file, the
/// language of the user interface and the default location.
/// Stored in a settings file in the local application data folder rather than in the configuration,
/// because a folder only exists on this computer and the language should not change with the configuration.
/// </summary>
public sealed class FileLocations
{
    public const string LogFileName = "EnigmaWin.log";

    private static readonly string AppDataFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EnigmaWin");

    /// <summary>File locations of this computer.</summary>
    public static FileLocations Current { get; } = new(Path.Combine(AppDataFolder, "settings.json"));

    /// <summary>Folder for the log file when no folder has been chosen.</summary>
    public static string DefaultLogFolder => Path.Combine(AppDataFolder, "Logs");

    private readonly string _settingsPath;

    public FileLocations(string settingsPath) => _settingsPath = settingsPath;

    private sealed record StoredLocations(string? DefaultResearchFolder, string? LogFolder, string? Language = null,
        DefaultLocation? DefaultLocation = null, bool DefaultLocationWasSet = false);

    /// <summary>Default base folder for new research projects, or null if none is set or the folder no longer exists.</summary>
    public string? DefaultResearchFolder => ExistingFolder(Load().DefaultResearchFolder);

    /// <summary>The chosen folder for the log file, or null if none is set or the folder no longer exists.</summary>
    public string? ChosenLogFolder => ExistingFolder(Load().LogFolder);

    /// <summary>Folder that is used for the log file: the chosen folder, otherwise <see cref="DefaultLogFolder"/>.</summary>
    public string LogFolder => ChosenLogFolder ?? DefaultLogFolder;

    public string LogFilePath => Path.Combine(LogFolder, LogFileName);

    /// <summary>Code of the chosen language, or null to follow the display language of Windows.
    /// Use <see cref="AppLanguage.Resolve(string?)"/> to find the language that is actually used.</summary>
    public string? Language => Load().Language;

    /// <summary>Stores the chosen language; null follows the display language of Windows.</summary>
    /// <exception cref="IOException">The settings could not be written.</exception>
    public void SetLanguage(string? language) =>
        Save(Load() with { Language = language });

    /// <summary>Stores the default research folder; null removes the setting.</summary>
    /// <exception cref="IOException">The settings could not be written.</exception>
    public void SetDefaultResearchFolder(string? folder) =>
        Save(Load() with { DefaultResearchFolder = folder });

    /// <summary>Stores the folder for the log file; null returns to <see cref="DefaultLogFolder"/>.</summary>
    /// <exception cref="IOException">The settings could not be written.</exception>
    public void SetLogFolder(string? folder) =>
        Save(Load() with { LogFolder = folder });

    /// <summary>The default location, or null if none is set.</summary>
    public DefaultLocation? DefaultLocation => Load().DefaultLocation;

    /// <summary>Stores the default location; null removes the setting.</summary>
    /// <exception cref="IOException">The settings could not be written.</exception>
    public void SetDefaultLocation(DefaultLocation? location) =>
        Save(Load() with { DefaultLocation = location, DefaultLocationWasSet = true });

    /// <summary>
    /// Takes over the home location that older versions stored in the configuration. Does nothing if the default
    /// location has ever been set (or removed) in the settings, or if the configuration has no home location.
    /// </summary>
    /// <exception cref="IOException">The settings could not be written.</exception>
    public void MigrateHomeLocation(CalculationConfig config)
    {
        if (config.HomeLatitude == 0.0 && config.HomeLongitude == 0.0) return;
        if (Load().DefaultLocationWasSet) return;
        SetDefaultLocation(new DefaultLocation((config.HomeLocationName ?? "").Trim(), config.HomeLatitude, config.HomeLongitude));
    }

    private StoredLocations Load()
    {
        try
        {
            if (!File.Exists(_settingsPath)) return new StoredLocations(null, null);
            return JsonSerializer.Deserialize<StoredLocations>(File.ReadAllText(_settingsPath))
                   ?? new StoredLocations(null, null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            Serilog.Log.Warning(ex, "FileLocations: could not read {Path}", _settingsPath);
            return new StoredLocations(null, null);
        }
    }

    private void Save(StoredLocations locations)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_settingsPath)!);
            File.WriteAllText(_settingsPath,
                JsonSerializer.Serialize(locations, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new IOException($"Could not write {_settingsPath}", ex);
        }
    }

    private static string? ExistingFolder(string? folder) =>
        !string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder) ? folder : null;
}
