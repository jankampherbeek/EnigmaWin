// IConfigContext.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using EnigmaWin.Sources.Features.Config;

namespace EnigmaWin.Sources.AppShell.State;

public interface IConfigContext
{
    UserConfiguration ActiveConfig { get; set; }

    /// <summary>The configuration currently selected for editing in the config list. Null when none selected.</summary>
    UserConfiguration? EditingConfig { get; set; }

    /// <summary>
    /// Raised when <see cref="ActiveConfig"/> is set and its calculation settings or used factors differ from
    /// the previous ones, so the charts in the session must be recalculated.
    /// </summary>
    event EventHandler? CalculationSettingsChanged;
}
