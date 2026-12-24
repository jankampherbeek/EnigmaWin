// RadixSearchViewModel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using EnigmaWin.Sources.AppShell.Navigation;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Data.Horoscope;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWin.Sources.Features.Radix.RadixSearch.UI;

public sealed partial class RadixSearchViewModel : ObservableObject
{
    private readonly IHoroscopeRepository  _repository;
    private readonly INavigationService    _navigationService;
    private readonly IChartSession         _chartSession;
    private readonly IRosetta              _rosetta;
    private readonly IProgressiveSession   _progressiveSession;
    private readonly IConfigContext?       _configContext;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasResults), nameof(HasNoResults))]
    private string _searchText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasErrorMessage))]
    private string? _errorMessage;

    public bool HasErrorMessage => !string.IsNullOrEmpty(ErrorMessage);

    public ObservableCollection<HoroscopeSearchRow> SearchResults { get; } = [];

    public bool HasResults   => SearchResults.Count > 0;
    public bool HasNoResults => SearchResults.Count == 0;

    public string LabelTitle      => _rosetta.GetText(RbFile.RadixSearch, "view.radixsearchscreen.title");
    public string LabelPartOfName => _rosetta.GetText(RbFile.RadixSearch, "view.radixsearchscreen.partofname");
    public string LabelSearch     => _rosetta.GetText(RbFile.RadixSearch, "view.radixsearchscreen.search");
    public string LabelNoResults  => _rosetta.GetText(RbFile.RadixSearch, "view.radixsearchscreen.noresults");
    public string LabelColName     => _rosetta.GetText(RbFile.RadixSearch, "view.radixsearchscreen.column.name");
    public string LabelColDateTime => _rosetta.GetText(RbFile.RadixSearch, "view.radixsearchscreen.column.datetime");
    public string LabelColLocation => _rosetta.GetText(RbFile.RadixSearch, "view.radixsearchscreen.column.location");
    public string LabelEdit          => _rosetta.GetText(RbFile.RadixSearch, "view.radixsearchscreen.edit");
    public string LabelDelete        => _rosetta.GetText(RbFile.RadixSearch, "view.radixsearchscreen.delete");
    public string LabelDeleteTitle   => _rosetta.GetText(RbFile.RadixSearch, "view.radixsearchscreen.delete.title");
    public string LabelDeleteMessage => _rosetta.GetText(RbFile.RadixSearch, "view.radixsearchscreen.delete.message");
    public string LabelDeleteConfirm => _rosetta.GetText(RbFile.RadixSearch, "view.radixsearchscreen.delete.confirm");
    public string LabelDeleteCancel  => _rosetta.GetText(RbFile.RadixSearch, "view.radixsearchscreen.delete.cancel");
    public string TooltipHelp        => _rosetta.GetText(RbFile.RadixSearch, "view.radixsearchscreen.help.tooltip");
    public string LabelHelpTitle     => _rosetta.GetText(RbFile.RadixSearch, "view.radixsearchscreen.help.title");
    public string HelpText           => _rosetta.GetText(RbFile.RadixSearch, "view.radixsearchscreen.help.text");

    public RadixSearchViewModel(
        IHoroscopeRepository repository,
        INavigationService   navigationService,
        IChartSession        chartSession,
        IRosetta             rosetta,
        IProgressiveSession  progressiveSession,
        IConfigContext?      configContext = null)
    {
        _repository        = repository;
        _navigationService = navigationService;
        _chartSession      = chartSession;
        _rosetta           = rosetta;
        _progressiveSession = progressiveSession;
        _configContext     = configContext;
    }

    public async Task SearchAsync()
    {
        ErrorMessage = null;
        var rows = await RadixSearchModel.SearchAsync(SearchText, _repository, _rosetta);
        SearchResults.Clear();
        foreach (var row in rows)
            SearchResults.Add(row);

        OnPropertyChanged(nameof(HasResults));
        OnPropertyChanged(nameof(HasNoResults));
    }

    internal void Select(HoroscopeSearchRow row)
    {
        var factorConfig = _configContext?.ActiveConfig.FactorConfig;
        var calcConfig  = _configContext?.ActiveConfig.CalculationConfig;
        var chart = RadixSearchModel.CalculateChart(row, factorConfig, calcConfig);
        _chartSession.Add(row.Name, chart, row.Latitude, row.Longitude, 0.0, row.HoroscopeId,
                          timeZoneOffsetHours: row.TimeZoneOffsetHours, gregorian: row.Gregorian);
        _navigationService.NavigateMain(AppRoutes.RadixChart);
        _navigationService.NavigateDetail(AppRoutes.RadixPositions);
    }

    /// <summary>
    /// Opens the edit screen for the stored horoscope. If the horoscope is also open in the session,
    /// that session chart is updated when the changes are saved.
    /// </summary>
    public async Task EditAsync(HoroscopeSearchRow row)
    {
        ErrorMessage = null;
        var horoscope = await _repository.FetchAsync(row.HoroscopeId);
        if (horoscope is null)
        {
            ErrorMessage = string.Format(
                _rosetta.GetText(RbFile.RadixOverview, "view.radixoverviewscreen.notfound").Replace("%s", "{0}"), row.Name);
            return;
        }

        _chartSession.EditingHoroscope  = horoscope;
        _chartSession.EditingNamedChart = SessionChart(row);
        _navigationService.NavigateMain(_chartSession.SelectedChart is not null
            ? AppRoutes.RadixChart
            : AppRoutes.MainRadixHome);
        _navigationService.NavigateDetail(AppRoutes.RadixEdit);
    }

    private NamedChart? SessionChart(HoroscopeSearchRow row) =>
        _chartSession.Charts.FirstOrDefault(c => c.HoroscopeId == row.HoroscopeId);

    /// <summary>The confirmation text; it also mentions how many events will be deleted with the horoscope.</summary>
    public async Task<string> DeleteMessageForAsync(HoroscopeSearchRow row)
    {
        var message = string.Format(LabelDeleteMessage.Replace("%s", "{0}"), row.Name);
        var count = (await _repository.FetchExclusiveEventIdsAsync(row.HoroscopeId)).Count;
        if (count == 0) return message;
        var events = _rosetta.GetText(RbFile.RadixSearch, "view.radixsearchscreen.delete.events").Replace("%s", "{0}");
        return message + "\n\n" + string.Format(events, count);
    }

    /// <summary>Deletes the stored horoscope with its events and removes its charts from the session.</summary>
    public async Task DeleteAsync(HoroscopeSearchRow row)
    {
        ErrorMessage = null;
        try
        {
            var eventIds = await _repository.FetchExclusiveEventIdsAsync(row.HoroscopeId);
            await _repository.DeleteAsync(row.HoroscopeId);
            foreach (var eventId in eventIds)
                _progressiveSession.ClearIfDeleted(eventId);
        }
        catch (Exception)
        {
            ErrorMessage = _rosetta.GetText(RbFile.RadixSearch, "view.radixsearchscreen.delete.failed");
            return;
        }
        if (SessionChart(row) is { } sessionChart)
            _chartSession.Remove(sessionChart);
        SearchResults.Remove(row);
        OnPropertyChanged(nameof(HasResults));
        OnPropertyChanged(nameof(HasNoResults));
    }
}
