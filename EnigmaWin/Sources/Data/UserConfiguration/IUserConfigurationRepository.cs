// IUserConfigurationRepository.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EnigmaWin.Sources.Features.Config;

namespace EnigmaWin.Sources.Data.UserConfiguration;

public interface IUserConfigurationRepository
{
    /// <summary>Returns all configurations sorted by name.</summary>
    Task<IReadOnlyList<Features.Config.UserConfiguration>> FetchAllAsync();

    /// <summary>Returns the currently active configuration, or null if none exists.</summary>
    Task<Features.Config.UserConfiguration?> FetchActiveAsync();

    /// <summary>
    /// Adds a new configuration. If it is the first configuration it is automatically set as active.
    /// Pass <paramref name="copyFrom"/> to copy sub-configs from an existing configuration.
    /// </summary>
    Task<Features.Config.UserConfiguration> AddAsync(string name,
        Features.Config.UserConfiguration? copyFrom = null);

    /// <summary>Creates the standard configuration. It is active and cannot be deleted.</summary>
    Task<Features.Config.UserConfiguration> AddStandardAsync(string name);

    /// <summary>
    /// Marks the standard configuration in databases created before the standard flag existed:
    /// the configuration with one of the given names (the names of the standard configuration).
    /// Does nothing when a standard configuration already exists.
    /// </summary>
    Task MarkStandardIfNeededAsync(IReadOnlyCollection<string> standardNames);

    /// <summary>Persists changes to an existing configuration.</summary>
    Task UpdateAsync(Features.Config.UserConfiguration config);

    /// <summary>
    /// Sets the given configuration as active and deactivates all others.
    /// </summary>
    Task SetActiveAsync(Guid id);

    /// <summary>
    /// Deletes a configuration.
    /// When the active configuration is deleted, the standard configuration becomes active.
    /// Throws <see cref="InvalidOperationException"/> when the configuration is the standard one or the only one,
    /// or when it is active and there is no standard configuration to take over.
    /// </summary>
    Task DeleteAsync(Guid id);
}
