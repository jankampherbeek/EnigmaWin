// ConfigEditViewModel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using EnigmaWin.Sources.AppShell.Navigation;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Data.UserConfiguration;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWin.Sources.Features.Config.UI;

public sealed partial class ConfigEditViewModel : ObservableObject, IUnsavedChangesEditor
{
    private readonly IUserConfigurationRepository _repo;
    private readonly INavigationService _nav;
    private readonly IConfigContext _configContext;
    private readonly IRosetta _rosetta;

    private string _originalName = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty))]
    [NotifyPropertyChangedFor(nameof(ConfigTitle))]
    private string _name = string.Empty;

    [ObservableProperty]
    private bool _isActive;

    /// <summary>The standard configuration cannot be deleted.</summary>
    public bool IsStandard { get; }

    public bool IsDirty => Name.Trim() != _originalName;

    // ── Localized labels ────────────────────────────────────────────────────

    public string LabelName          => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.edit.namelabel");
    public string LabelSettings      => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.edit.settings");
    public string LabelSave          => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.edit.save");
    public string LabelActiveToggle  => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.edit.activetoggle");
    public string LabelActiveFooter  => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.edit.activefooter");
    public string LabelCancel        => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.cancel");
    public string LabelHelpTooltip   => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.help.tooltip");
    public string LabelHelpTitle     => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.help.title");
    public string LabelHelpClose     => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.help.close");
    public string LabelHelpLine1     => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.help.line1");
    public string LabelHelpLine2     => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.help.line2");
    public string LabelRestoreDefaults => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.edit.restoredefaults");
    public string LabelRestoreTitle  => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.edit.alert.restoretitle");
    public string LabelRemove        => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.edit.remove");
    public string LabelStandardFooter => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.edit.standardfooter");
    public string LabelDeleteTitle   => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.list.alert.deletetitle");
    public string LabelSetActive     => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.edit.activetoggle");

    public string LabelCalcSection        => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.section.calculation");
    public string LabelDisplaySection     => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.section.display");
    public string LabelGlyphsSection      => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.section.glyphs");
    public string LabelFactorsSection     => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.section.factors");
    public string LabelAspectsSection     => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.section.aspects");
    public string LabelOrbsSection        => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.section.orbs");
    public string LabelProgressionsSection => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.section.progressions");
    public string LabelFixStarsSection     => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.section.fixstars");

    public string ConfigTitle => string.IsNullOrWhiteSpace(Name)
        ? _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.edit.fallbacktitle")
        : Name;

    public ConfigEditViewModel(
        IUserConfigurationRepository repo,
        INavigationService nav,
        IConfigContext configContext,
        IRosetta rosetta)
    {
        _repo = repo;
        _nav = nav;
        _configContext = configContext;
        _rosetta = rosetta;

        var config = _configContext.EditingConfig;
        if (config is not null)
        {
            _name = config.Name;
            _originalName = config.Name;
            _isActive = config.IsActive;
            IsStandard = config.IsStandard;
        }
    }

    // ── Save / Revert ───────────────────────────────────────────────────────

    Task IUnsavedChangesEditor.SaveAsync() => SaveAsync();

    void IUnsavedChangesEditor.Revert()    => Revert();


    internal async Task SaveAsync()
    {
        var config = _configContext.EditingConfig;
        if (config is null) return;

        var trimmed = Name.Trim();
        if (string.IsNullOrEmpty(trimmed)) return;

        config.Name = trimmed;
        await _repo.UpdateAsync(config);
        if (config.Id == _configContext.ActiveConfig.Id)
            _configContext.ActiveConfig = config;
        _originalName = trimmed;
        Name = trimmed;
        OnPropertyChanged(nameof(IsDirty));
        OnPropertyChanged(nameof(ConfigTitle));
    }

    internal void Revert()
    {
        Name = _originalName;
    }

    // ── Set Active ──────────────────────────────────────────────────────────

    internal async Task SetActiveAsync()
    {
        var config = _configContext.EditingConfig;
        if (config is null || config.IsActive) return;

        await _repo.SetActiveAsync(config.Id);
        config.IsActive = true;
        _configContext.ActiveConfig = config;
        IsActive = true;
    }

    // ── Restore defaults ────────────────────────────────────────────────────

    public string RestoreMessage => string.Format(
        _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.edit.alert.restoremessage"),
        _configContext.EditingConfig?.Name ?? Name);

    /// <summary>Resets all settings of the configuration being edited to their default values; the name is kept.
    /// Like the Apple version.</summary>
    internal async Task RestoreDefaultsAsync()
    {
        var config = _configContext.EditingConfig;
        if (config is null) return;

        config.CalculationConfig  = CalculationConfig.Default;
        config.DisplayConfig      = DisplayConfig.Default;
        config.GlyphsConfig       = GlyphsConfig.Default;
        config.FactorConfig       = FactorConfig.Default;
        config.AspectConfig       = AspectConfig.Default;
        config.OrbConfig          = OrbConfig.Default;
        config.ProgressionsConfig = ProgressionsConfig.Default;
        config.FixStarConfig      = FixStarConfig.Default;

        await _repo.UpdateAsync(config);
        // Glyphs, sign colors and open charts follow the active configuration.
        if (config.Id == _configContext.ActiveConfig.Id)
            _configContext.ActiveConfig = config;
    }

    // ── Delete ──────────────────────────────────────────────────────────────

    public string DeleteMessage => string.Format(
        _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.list.alert.deletemessage"),
        _configContext.EditingConfig?.Name ?? Name);

    /// <summary>
    /// Deletes the configuration being edited and shows the active configuration. When the active configuration
    /// is deleted, the standard configuration becomes active. Like the Apple version.
    /// </summary>
    internal async Task DeleteAsync()
    {
        var config = _configContext.EditingConfig;
        if (config is null || config.IsStandard) return;

        try
        {
            await _repo.DeleteAsync(config.Id);
        }
        catch (InvalidOperationException)
        {
            return;   // Deletion not allowed (last configuration, or no standard configuration to take over)
        }

        // A changed name of the deleted configuration has nothing to be saved to.
        _originalName = Name.Trim();
        OnPropertyChanged(nameof(IsDirty));

        var active = await _repo.FetchActiveAsync();
        if (active is null) return;
        _configContext.EditingConfig = active;
        // Also refreshes the configuration list.
        _configContext.ActiveConfig = active;
        _nav.NavigateDetail(AppRoutes.ConfigEdit, new ConfigEditNavigationParameter(active.Id));
    }

    // ── Section navigation ──────────────────────────────────────────────────

    internal void NavigateTo(string sectionRoute) => _nav.NavigateDetail(sectionRoute);
}
