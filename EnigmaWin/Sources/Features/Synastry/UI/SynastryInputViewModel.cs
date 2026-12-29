// SynastryInputViewModel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Collections.ObjectModel;
using System.Linq;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EnigmaWin.Sources.AppShell.Navigation;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Data.Horoscope;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Radix.RadixSearch.UI;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWin.Sources.Features.Synastry.UI;

public sealed partial class SynastryInputViewModel : ObservableObject
{
    private readonly IHoroscopeRepository _repository;
    private readonly INavigationService   _navigationService;
    private readonly SynastryModel        _synastryModel;
    private readonly IConfigContext       _configContext;
    private readonly IChartSession        _chartSession;
    private readonly IRosetta             _rosetta;

    /// <summary>True after a search, until the results are removed. Without a search there is no text 'no results'.</summary>
    private bool _hasSearched;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSearchResults), nameof(HasNoSearchResults))]
    private string _searchText = string.Empty;

    public ObservableCollection<HoroscopeSearchRow> SearchResults { get; } = [];

    public bool HasSearchResults   => SearchResults.Count > 0;
    public bool HasNoSearchResults => _hasSearched && SearchResults.Count == 0;

    public ObservableCollection<NamedChart> SelectedCharts { get; } = [];

    public bool HasNoSelectedCharts => SelectedCharts.Count == 0;

    /// <summary>Charts already available in the chart session, offered for quick selection.</summary>
    public ObservableCollection<SynastrySessionRow> SessionCharts { get; } = [];

    public bool HasNoSessionCharts => SessionCharts.Count == 0;
    public bool HasExactlyTwo       => _synastryModel.HasExactlyTwo;
    public bool HasTwoOrMore        => _synastryModel.HasTwoOrMore;

    public SynastryInputViewModel(
        IHoroscopeRepository repository,
        INavigationService   navigationService,
        SynastryModel        synastryModel,
        IConfigContext       configContext,
        IChartSession        chartSession,
        IRosetta             rosetta)
    {
        _repository        = repository;
        _navigationService = navigationService;
        _synastryModel      = synastryModel;
        _configContext      = configContext;
        _chartSession       = chartSession;
        _rosetta            = rosetta;

        foreach (var chart in _synastryModel.SelectedCharts)
            SelectedCharts.Add(chart);
        RefreshSessionCharts();
    }

    // ── Labels ────────────────────────────────────────────────────────────────

    public string LabelTitle            => T("view.synastry.title");
    public string LabelSelectedHeader   => T("view.synastry.selected.header");
    public string LabelSelectedEmpty    => T("view.synastry.selected.empty");
    public string LabelSelectedMinHint  => T("view.synastry.selected.minhint");
    public string LabelRemove           => T("view.synastry.selected.remove");
    public string LabelSessionHeader    => T("view.synastry.session.header");
    public string LabelSessionEmpty     => T("view.synastry.session.empty");
    public string LabelSearchHeader     => T("view.synastry.search.header");
    public string LabelPartOfName       => T("view.synastry.search.partofname");
    public string LabelSearchButton     => T("view.synastry.search.button");
    public string LabelSearchNoResults  => T("view.synastry.search.noresults");
    public string LabelButtonCompare              => T("view.synastry.button.compare");
    public string LabelButtonComposite            => T("view.synastry.button.composite");
    public string LabelButtonCombine              => T("view.synastry.button.combine");
    public string LabelButtonAspectComparison     => T("view.synastry.button.aspectcomparison");
    public string LabelButtonMidpointComparison   => T("view.synastry.button.midpointcomparison");
    public string LabelButtonDeclinationComparison => T("view.synastry.button.declinationcomparison");
    public string LabelHelp             => T("view.synastry.help.input");

    // ── Search ────────────────────────────────────────────────────────────────

    [RelayCommand]
    private async Task SearchAsync()
    {
        var rows = await RadixSearchModel.SearchAsync(SearchText, _repository, _rosetta);
        SearchResults.Clear();
        foreach (var row in rows)
            SearchResults.Add(row);
        _hasSearched = true;
        OnPropertyChanged(nameof(HasSearchResults));
        OnPropertyChanged(nameof(HasNoSearchResults));
    }

    private void ClearSearch()
    {
        SearchResults.Clear();
        _hasSearched = false;
        SearchText = string.Empty;
        OnPropertyChanged(nameof(HasSearchResults));
        OnPropertyChanged(nameof(HasNoSearchResults));
    }

    /// <summary>Calculates the chart for a search result, adds it to the chart session (the overview) and to the
    /// selection. A chart that is already in the session (same name and Julian Day) is reused, so it stays
    /// available after removal from the selection. The chart that is selected in the session does not change.</summary>
    public void AddFromSearch(HoroscopeSearchRow row)
    {
        var factorConfig = _configContext.ActiveConfig.FactorConfig;
        var calcConfig   = _configContext.ActiveConfig.CalculationConfig;
        var chart = RadixSearchModel.CalculateChart(row, factorConfig, calcConfig);

        var sessionChart = _chartSession.Charts.FirstOrDefault(c =>
            c.Name == row.Name && c.Chart.JulianDay == chart.JulianDay);
        if (sessionChart is null)
        {
            var previousSelection = _chartSession.Selected;
            _chartSession.Add(row.Name, chart, row.Latitude, row.Longitude, 0.0, row.HoroscopeId,
                              timeZoneOffsetHours: row.TimeZoneOffsetHours, gregorian: row.Gregorian);
            if (previousSelection is not null) _chartSession.Select(previousSelection);
            sessionChart = _chartSession.Charts[^1];
        }

        AddChart(sessionChart, new GeoLocation(sessionChart.Latitude, sessionChart.Longitude));
        RefreshSessionCharts();
    }

    /// <summary>Adds an already-calculated chart from the chart session. Already selected charts are ignored.</summary>
    public void AddFromSession(SynastrySessionRow row)
    {
        if (row.IsSelected) return;
        var chart = row.Chart;
        AddChart(chart, new GeoLocation(chart.Latitude, chart.Longitude));
    }

    public void RemoveChart(NamedChart chart)
    {
        _synastryModel.Remove(chart);
        SelectedCharts.Remove(chart);
        NotifySelectionChanged();
    }

    private void AddChart(NamedChart chart, GeoLocation? location = null)
    {
        var before = _synastryModel.SelectedCharts.Count;
        _synastryModel.Add(chart, location);
        if (_synastryModel.SelectedCharts.Count == before) return; // duplicate, ignored

        SelectedCharts.Add(chart);
        NotifySelectionChanged();
        // The search is finished as soon as a second (or later) chart is selected, as in EnigmaApl.
        if (HasTwoOrMore) ClearSearch();
    }

    private void NotifySelectionChanged()
    {
        OnPropertyChanged(nameof(HasNoSelectedCharts));
        OnPropertyChanged(nameof(HasExactlyTwo));
        OnPropertyChanged(nameof(HasTwoOrMore));
        RefreshSessionCharts();
    }

    /// <summary>Rebuilds the session list, marking charts that are already selected (same name and Julian Day).</summary>
    private void RefreshSessionCharts()
    {
        SessionCharts.Clear();
        foreach (var chart in _chartSession.Charts)
        {
            var isSelected = _synastryModel.SelectedCharts.Any(c =>
                c.Name == chart.Name && c.Chart.JulianDay == chart.Chart.JulianDay);
            SessionCharts.Add(new SynastrySessionRow(chart, isSelected));
        }
        OnPropertyChanged(nameof(HasNoSessionCharts));
    }

    // ── Navigation ────────────────────────────────────────────────────────────

    [RelayCommand]
    private void OpenCompare()
    {
        if (!HasExactlyTwo) return;
        _navigationService.NavigateDetail(AppRoutes.SynastryCompare);
    }

    [RelayCommand]
    private void OpenAspectComparison()
    {
        if (!HasExactlyTwo) return;
        _navigationService.NavigateDetail(AppRoutes.SynastryAspectComparison);
    }

    [RelayCommand]
    private void OpenComposite()
    {
        if (!HasTwoOrMore) return;
        _navigationService.NavigateDetail(AppRoutes.SynastryComposite);
    }

    [RelayCommand]
    private void OpenCombine()
    {
        if (!HasTwoOrMore) return;
        _navigationService.NavigateDetail(AppRoutes.SynastryCombine);
    }

    [RelayCommand]
    private void OpenMidpointComparison()
    {
        if (!HasExactlyTwo) return;
        _navigationService.NavigateDetail(AppRoutes.SynastryMidpointComparison);
    }

    [RelayCommand]
    private void OpenDeclinationComparison()
    {
        if (!HasExactlyTwo) return;
        _navigationService.NavigateDetail(AppRoutes.SynastryDeclinationComparison);
    }

    private string T(string key) => _rosetta.GetText(RbFile.Synastry, key);
}
