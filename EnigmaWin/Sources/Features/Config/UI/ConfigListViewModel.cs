// ConfigListViewModel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using EnigmaWin.Sources.AppShell.Navigation;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Data.UserConfiguration;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWin.Sources.Features.Config.UI;

public sealed partial class ConfigListViewModel : ObservableObject
{
    private readonly IUserConfigurationRepository _repo;
    private readonly INavigationService _nav;
    private readonly IConfigContext _configContext;
    private readonly IRosetta _rosetta;
    private readonly IUnsavedChangesGuard _unsavedChanges;
    private bool _restoringSelection;

    public ObservableCollection<UserConfiguration> Configurations { get; } = [];

    [ObservableProperty]
    private UserConfiguration? _selectedConfig;

    [ObservableProperty]
    private bool _isAddPanelVisible;

    [ObservableProperty]
    private string _newConfigName = string.Empty;

    [ObservableProperty]
    private UserConfiguration? _basedOnConfig;

    // ── Localized labels ────────────────────────────────────────────────────

    public string LabelTitle        => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.list.title");
    public string LabelAdd          => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.list.new");
    public string LabelActiveBadge  => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.list.activebadge");
    public string LabelCancel       => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.cancel");
    public string LabelNewTitle     => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.new.sheettitle");
    public string LabelNewName      => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.new.namelabel");
    public string LabelNewNamePlaceholder => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.new.nameplaceholder");
    public string LabelNewBasedOn   => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.new.basedon");
    public string LabelNewBasedOnFooter => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.new.basedonfooter");
    public string LabelStandardBadge => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.list.standardbadge");
    public string LabelNewDefaults  => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.new.defaults");
    public string LabelNewCreate    => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.new.create");
    public string LabelEmptyTitle   => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.empty.title");
    public string LabelEmptyDesc    => _rosetta.GetText(RbFile.ConfigEdit, "view.configedit.empty.description");

    public ConfigListViewModel(
        IUserConfigurationRepository repo,
        INavigationService nav,
        IConfigContext configContext,
        IRosetta rosetta,
        IUnsavedChangesGuard unsavedChanges)
    {
        _repo = repo;
        _nav = nav;
        _configContext = configContext;
        _rosetta = rosetta;
        _unsavedChanges = unsavedChanges;
        if (_configContext is INotifyPropertyChanged notifyConfig)
            notifyConfig.PropertyChanged += OnConfigContextPropertyChanged;

        _ = LoadAsync();
    }

    private void OnConfigContextPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // A section editor sets ActiveConfig when it saves the active configuration. Only refresh the list:
        // selecting a configuration here would navigate away from the editor (and ask about unsaved changes
        // while the editor is still saving).
        if (e.PropertyName == nameof(IConfigContext.ActiveConfig))
            _ = LoadAsync(selectConfig: false);
    }

    // ── Data loading ────────────────────────────────────────────────────────

    /// <param name="selectConfig">True: select the active configuration and open it. False: only refresh the
    /// list and keep showing the configuration that is being edited.</param>
    private async Task LoadAsync(bool selectConfig = true)
    {
        var all = await _repo.FetchAllAsync();
        _restoringSelection = true;
        try
        {
            Configurations.Clear();
            foreach (var c in all)
                Configurations.Add(c);
            if (!selectConfig)
            {
                var editingId = _configContext.EditingConfig?.Id ?? SelectedConfig?.Id;
                SelectedConfig = Configurations.FirstOrDefault(c => c.Id == editingId);
                return;
            }
        }
        finally { _restoringSelection = false; }

        // The active configuration can change (e.g. saved when leaving the configuration workspace);
        // only navigate while this list is the screen being shown.
        if (_nav.CurrentMainRoute != AppRoutes.MainConfigHome) return;

        // Auto-select the active config, or the first one available
        var autoSelect = Configurations.FirstOrDefault(c => c.IsActive)
                      ?? Configurations.FirstOrDefault();
        if (autoSelect is not null)
            SelectConfig(autoSelect);
    }

    // ── Selection ───────────────────────────────────────────────────────────

    internal void SelectConfig(UserConfiguration config)
    {
        if (_restoringSelection) return;

        // Section editors save into EditingConfig, so switching to another configuration waits until
        // unsaved changes are saved or discarded. On cancel the list returns to the configuration being edited.
        var editing = _configContext.EditingConfig;
        _unsavedChanges.Perform(() =>
        {
            SelectedConfig = config;
            _configContext.EditingConfig = config;
            _nav.NavigateDetail(AppRoutes.ConfigEdit, new ConfigEditNavigationParameter(config.Id));
        },
        onCancel: () => SynchronizationContext.Current?.Post(_ =>
        {
            _restoringSelection = true;
            try { SelectedConfig = Configurations.FirstOrDefault(c => c.Id == editing?.Id); }
            finally { _restoringSelection = false; }
        }, null));
    }

    // ── Add config ──────────────────────────────────────────────────────────

    internal async Task AddConfigAsync()
    {
        var name = NewConfigName.Trim();
        if (string.IsNullOrEmpty(name)) return;

        var newConfig = await _repo.AddAsync(name, BasedOnConfig);

        // Insert in alphabetical order
        var insertIndex = Configurations
            .TakeWhile(c => string.Compare(c.Name, newConfig.Name, StringComparison.OrdinalIgnoreCase) < 0)
            .Count();
        Configurations.Insert(insertIndex, newConfig);

        IsAddPanelVisible = false;
        NewConfigName = string.Empty;
        BasedOnConfig = null;

        SelectConfig(newConfig);
    }

    internal void CancelAdd()
    {
        IsAddPanelVisible = false;
        NewConfigName = string.Empty;
        BasedOnConfig = null;
    }

    // ── Set active ──────────────────────────────────────────────────────────

    internal async Task SetActiveAsync(UserConfiguration config)
    {
        await _repo.SetActiveAsync(config.Id);
        _configContext.ActiveConfig = config;
        await LoadAsync();
    }
}
