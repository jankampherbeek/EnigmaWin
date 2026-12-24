// RadixOverviewViewModel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using EnigmaWin.Sources.AppShell.Navigation;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Data.Horoscope;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWin.Sources.Features.Radix.RadixOverview.UI;

public sealed partial class RadixOverviewViewModel : ObservableObject
{
    private readonly IChartSession        _chartSession;
    private readonly INavigationService   _navigationService;
    private readonly IRosetta             _rosetta;
    private readonly IHoroscopeRepository _horoscopeRepository;
    private readonly IProgressiveSession  _progressiveSession;

    public ObservableCollection<SessionChartRow> SessionRows { get; } = [];

    public bool HasRows   => SessionRows.Count > 0;
    public bool HasNoRows => SessionRows.Count == 0;

    public string LabelTitle        => _rosetta.GetText(RbFile.RadixOverview, "view.radixoverviewscreen.title");
    public string LabelNewChart     => _rosetta.GetText(RbFile.RadixOverview, "view.radixoverviewscreen.newchart");
    public string LabelSearchChart  => _rosetta.GetText(RbFile.RadixOverview, "view.radixoverviewscreen.searchchart");
    public string LabelSessionGroup => _rosetta.GetText(RbFile.RadixOverview, "view.radixoverviewscreen.sessiongroup");
    public string LabelNoCharts     => _rosetta.GetText(RbFile.RadixOverview, "view.radixoverviewscreen.nocharts");
    public string LabelColName      => _rosetta.GetText(RbFile.RadixOverview, "view.radixoverviewscreen.column.name");
    public string LabelColDateTime  => _rosetta.GetText(RbFile.RadixOverview, "view.radixoverviewscreen.column.datetime");
    public string LabelSelect       => _rosetta.GetText(RbFile.RadixOverview, "view.radixoverviewscreen.select");
    public string LabelEdit         => _rosetta.GetText(RbFile.RadixOverview, "view.radixoverviewscreen.edit");
    public string LabelDelete       => _rosetta.GetText(RbFile.RadixOverview, "view.radixoverviewscreen.delete");
    public string LabelSave         => _rosetta.GetText(RbFile.RadixOverview, "view.radixoverviewscreen.save");
    public string LabelDeleteTitle  => _rosetta.GetText(RbFile.RadixOverview, "view.radixoverviewscreen.delete.title");
    public string LabelDeleteMessage => _rosetta.GetText(RbFile.RadixOverview, "view.radixoverviewscreen.delete.message");
    public string TooltipHelp       => _rosetta.GetText(RbFile.RadixOverview, "view.radixoverviewscreen.help.tooltip");
    public string LabelHelpTitle    => _rosetta.GetText(RbFile.RadixOverview, "view.radixoverviewscreen.help.title");
    public string HelpText          => _rosetta.GetText(RbFile.RadixOverview, "view.radixoverviewscreen.help.text");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasErrorMessage))]
    private string? _errorMessage;

    public bool HasErrorMessage => !string.IsNullOrEmpty(ErrorMessage);

    public RadixOverviewViewModel(
        IChartSession        chartSession,
        INavigationService   navigationService,
        IRosetta             rosetta,
        IHoroscopeRepository horoscopeRepository,
        IProgressiveSession  progressiveSession)
    {
        _chartSession        = chartSession;
        _navigationService   = navigationService;
        _rosetta             = rosetta;
        _horoscopeRepository = horoscopeRepository;
        _progressiveSession  = progressiveSession;

        _chartSession.PropertyChanged += OnSessionPropertyChanged;
        _ = RefreshRowsAsync();
    }

    internal void NewChart()
    {
        NavigateMainToChart();
        _navigationService.NavigateDetail(AppRoutes.RadixInput,
            new RadixInputNavigationParameter(System.Guid.NewGuid()));
    }

    internal void SearchChart()
    {
        _navigationService.NavigateMain(AppRoutes.RadixSearch);
        _navigationService.NavigateDetail(AppRoutes.RadixChart);
    }

    private void NavigateMainToChart()
    {
        var route = _chartSession.SelectedChart is not null
            ? AppRoutes.RadixChart
            : AppRoutes.MainRadixHome;
        _navigationService.NavigateMain(route);
    }

    internal void Select(SessionChartRow row)
    {
        _chartSession.Select(row.NamedChart);
        _navigationService.NavigateMain(AppRoutes.RadixChart);
        _navigationService.NavigateDetail(AppRoutes.RadixPositions);
    }

    internal async Task EditAsync(SessionChartRow row)
    {
        ErrorMessage = null;
        var horoscope = await RadixOverviewModel.FindStoredHoroscopeAsync(row.NamedChart, _horoscopeRepository);
        if (horoscope is null)
        {
            ErrorMessage = NotFoundMessage(row);
            return;
        }

        _chartSession.EditingHoroscope = horoscope;
        _chartSession.EditingNamedChart = row.NamedChart;
        NavigateMainToChart();
        _navigationService.NavigateDetail(AppRoutes.RadixEdit);
    }

    /// <summary>
    /// Looks up the stored horoscope for the row, so the screen can ask for confirmation.
    /// Sets an error message and returns null when it cannot be found.
    /// </summary>
    internal async Task<Domain.Horoscope?> PrepareDeleteAsync(SessionChartRow row)
    {
        ErrorMessage = null;
        var horoscope = await RadixOverviewModel.FindStoredHoroscopeAsync(row.NamedChart, _horoscopeRepository);
        if (horoscope is null)
            ErrorMessage = NotFoundMessage(row);
        return horoscope;
    }

    /// <summary>Stores a chart that is not in the database yet; the row then shows 'Edit' and 'Delete'.</summary>
    internal async Task SaveAsync(SessionChartRow row)
    {
        ErrorMessage = null;
        if (row.NamedChart.SaveData is not { } data)
        {
            ErrorMessage = _rosetta.GetText(RbFile.RadixOverview, "view.radixoverviewscreen.save.failed");
            return;
        }
        try
        {
            await RadixOverviewModel.SaveAsync(data, _horoscopeRepository);
            _chartSession.MarkStored(row.NamedChart, data.Horoscope.Id);
        }
        catch (Exception)
        {
            ErrorMessage = _rosetta.GetText(RbFile.RadixOverview, "view.radixoverviewscreen.save.failed");
        }
    }

    /// <summary>The confirmation text; it also mentions how many events will be deleted with the horoscope.</summary>
    public async Task<string> DeleteMessageForAsync(Domain.Horoscope horoscope)
    {
        var message = string.Format(LabelDeleteMessage.Replace("%s", "{0}"), horoscope.Name);
        var count = (await _horoscopeRepository.FetchExclusiveEventIdsAsync(horoscope.Id)).Count;
        if (count == 0) return message;
        var events = _rosetta.GetText(RbFile.RadixOverview, "view.radixoverviewscreen.delete.events").Replace("%s", "{0}");
        return message + "\n\n" + string.Format(events, count);
    }

    /// <summary>Deletes the stored horoscope with its events and removes the chart from the session.</summary>
    internal async Task DeleteAsync(SessionChartRow row, Domain.Horoscope horoscope)
    {
        try
        {
            var eventIds = await _horoscopeRepository.FetchExclusiveEventIdsAsync(horoscope.Id);
            await _horoscopeRepository.DeleteAsync(horoscope.Id);
            foreach (var eventId in eventIds)
                _progressiveSession.ClearIfDeleted(eventId);
            _chartSession.Remove(row.NamedChart);
        }
        catch (Exception)
        {
            ErrorMessage = _rosetta.GetText(RbFile.RadixOverview, "view.radixoverviewscreen.delete.failed");
        }
    }

    private string NotFoundMessage(SessionChartRow row) =>
        string.Format(_rosetta.GetText(RbFile.RadixOverview, "view.radixoverviewscreen.notfound").Replace("%s", "{0}"), row.Name);

    private void OnSessionPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(IChartSession.Charts) or nameof(IChartSession.Selected))
            _ = RefreshRowsAsync();
    }

    private int _refreshGeneration;

    private async Task RefreshRowsAsync()
    {
        var generation  = ++_refreshGeneration;
        var labelSelect = LabelSelect;
        var labelEdit   = LabelEdit;
        var labelDelete = LabelDelete;
        var labelSave   = LabelSave;
        var selectedId  = _chartSession.Selected?.Id;
        var charts      = _chartSession.Charts.ToList();

        var stored = new bool[charts.Count];
        for (var i = 0; i < charts.Count; i++)
        {
            try
            {
                stored[i] = await RadixOverviewModel.IsStoredAsync(charts[i], _horoscopeRepository);
            }
            catch (Exception)
            {
                stored[i] = charts[i].HoroscopeId is not null;
            }
        }
        // A newer refresh started while the database was read: let that one fill the rows.
        if (generation != _refreshGeneration) return;

        SessionRows.Clear();
        for (var i = 0; i < charts.Count; i++)
            SessionRows.Add(new SessionChartRow(charts[i], labelSelect, labelEdit, labelDelete, labelSave,
                stored[i], charts[i].Id == selectedId));

        OnPropertyChanged(nameof(HasRows));
        OnPropertyChanged(nameof(HasNoRows));
    }
}
