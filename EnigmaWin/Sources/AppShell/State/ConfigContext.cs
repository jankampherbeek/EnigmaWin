// ConfigContext.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.ChartDrawing.WheelDrawing;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Shared.Glyphs;

namespace EnigmaWin.Sources.AppShell.State;

public sealed partial class ConfigContext : ObservableObject, IConfigContext
{
    private UserConfiguration _activeConfig = UserConfiguration.Default;

    // Snapshot of the settings that affect chart calculation. Config objects are edited in place and then
    // assigned again, so comparing the old and new ActiveConfig instance is not enough to detect a change.
    private CalculationConfig _calculationSnapshot = UserConfiguration.Default.CalculationConfig;
    private Factors[] _factorsSnapshot = UsedFactors(UserConfiguration.Default.ForCalculation());

    public event EventHandler? CalculationSettingsChanged;

    [ObservableProperty]
    private UserConfiguration? _editingConfig;

    /// <summary>The active configuration, with the factor settings as they apply to its observer position
    /// (in a heliocentric configuration Earth takes the place of the Sun).</summary>
    public UserConfiguration ActiveConfig
    {
        get => _activeConfig;
        set
        {
            if (SetProperty(ref _activeConfig, value.ForCalculation()))
            {
                GlyphSelector.Configure(_activeConfig.GlyphsConfig);
                SignColorSelector.Configure(_activeConfig.DisplayConfig);
            }
            RaiseIfCalculationSettingsChanged();
        }
    }

    /// <summary>The factors that are marked as used in the given configuration.</summary>
    public static Factors[] UsedFactors(UserConfiguration config) =>
        config.FactorConfig.Settings.Where(s => s.IsUsed).Select(s => s.Factor).ToArray();

    private void RaiseIfCalculationSettingsChanged()
    {
        var calculation = _activeConfig.CalculationConfig;
        var factors     = UsedFactors(_activeConfig);
        if (calculation == _calculationSnapshot && factors.SequenceEqual(_factorsSnapshot)) return;
        _calculationSnapshot = calculation;
        _factorsSnapshot     = factors;
        CalculationSettingsChanged?.Invoke(this, EventArgs.Empty);
    }
}
