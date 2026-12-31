// SecondaryViewModel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Data.Horoscope;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.ChartDrawing;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Progressive.Events;
using EnigmaWin.Sources.Features.Progressive.Events.UI;
using EnigmaWin.Sources.Features.ChartDrawing.WheelDrawing;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Midpoints;
using EnigmaWin.Sources.Features.Shared.Conversion;
using EnigmaWin.Sources.Features.Shared.Glyphs;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWin.Sources.Features.Progressive;

namespace EnigmaWin.Sources.Features.Progressive.TransitSecDir.UI;

public partial class SecondaryViewModel : ObservableObject
{
    private readonly ProgressiveOrchestrator _orchestrator;
    private readonly IConfigContext          _configContext;
    private readonly IChartSession           _chartSession;
    private readonly IProgressiveSession     _progressiveSession;
    private readonly IHoroscopeRepository    _horoscopeRepository;
    private readonly EventsOrchestrator      _eventsOrchestrator;
    private readonly IRosetta                _rosetta;

    [ObservableProperty][NotifyPropertyChangedFor(nameof(HasEvents))]
    private ObservableCollection<EventRow> _eventRows = [];

    [ObservableProperty][NotifyPropertyChangedFor(nameof(HasResults))]
    private ObservableCollection<TransitPositionRow> _positionRows = [];

    /// <summary>Progressed Ascendant, MC and house cusps; empty when no cusp method is selected.</summary>
    [ObservableProperty][NotifyPropertyChangedFor(nameof(HasCuspRows))]
    private ObservableCollection<TransitPositionRow> _cuspRows = [];

    [ObservableProperty]
    private ObservableCollection<TransitMatchRow> _matchRows = [];

    [ObservableProperty]
    private ObservableCollection<ProgressiveMidpointRow> _radixMidpointRows = [];
    [ObservableProperty]
    private ObservableCollection<ProgressiveMidpointRow> _progressiveMidpointRows = [];
    [ObservableProperty] private IReadOnlyList<MidpointMatch> _radixMidpointMatches      = [];
    [ObservableProperty] private IReadOnlyList<MidpointMatch> _progressiveMidpointMatches = [];
    [ObservableProperty] private MidpointDialType             _midpointDialType = MidpointDialType.Dial360;

    [ObservableProperty] private ChartEvent? _selectedEvent;
    [ObservableProperty] private NamedChart? _selectedChart;
    [ObservableProperty] private string _errorMessage = string.Empty;
    [ObservableProperty] private bool   _hasError;
    [ObservableProperty] private int    _activeTab;      // 0=Positions, 1=Aspects, 2=Midpoints, 3=DualWheel
    [ObservableProperty] private bool   _isBlackWhite  = false;
    [ObservableProperty] private bool   _hideAspects   = false;

    [ObservableProperty, NotifyPropertyChangedFor(nameof(DrawingType))] private WheelPlotData   _radixPlotData    = WheelPlotData.Empty;


    /// <summary>Drawing type of the chart wheel, from the active configuration.</summary>

    public DrawingTypes DrawingType => _configContext.ActiveConfig.DisplayConfig.DrawingType;
    [ObservableProperty] private WheelPlotItem[] _transitPlotItems = [];

    /// <summary>Progressed house cusps (index 0 = cusp 1), shown in the ring of the dual wheel.</summary>
    [ObservableProperty] private double[] _secondaryCuspLongitudes = [];

    /// <summary>Method for progressed cusps. Changing it clears the results.</summary>
    [ObservableProperty] private SecondaryCuspMethods _cuspMethod = SecondaryCuspMethods.None;

    private List<ChartEvent>                         _rawEvents  = [];
    private Dictionary<Factors, ProgressivePosition> _results    = [];
    private FullChart?                               _radixChart;
    private SecondaryCuspPositions?                  _cuspPositions;
    private double?                                  _natalJulianDay;

    public bool HasEvents  => EventRows.Count > 0;
    public bool HasResults => PositionRows.Count > 0;
    public bool HasCuspRows => CuspRows.Count > 0;
    public bool HasCharts  => _chartSession.Charts.Count > 0;
    public IReadOnlyList<NamedChart> Charts => _chartSession.Charts;

    public WheelTheme Theme       => IsBlackWhite ? WheelTheme.BlackWhite : WheelTheme.Color;
    public bool       ShowAspects => !HideAspects;

    // Labels — input screen
    public string LabelTitle        => _rosetta.GetText(RbFile.Secondary, "view.secondaryscreen.title");
    public string LabelFactsheetTooltip => _rosetta.GetText(RbFile.Localizable, "shared.btn.factsheet");
    public string LabelNoSession    => _rosetta.GetText(RbFile.Secondary, "view.secondaryscreen.nosession");
    public string LabelChartSection => _rosetta.GetText(RbFile.Secondary, "view.secondaryscreen.chartsection");
    public string LabelEventsHeader => _rosetta.GetText(RbFile.Secondary, "view.secondaryscreen.eventsheader");
    public string LabelNoEvents     => _rosetta.GetText(RbFile.Secondary, "view.secondaryscreen.noevents");
    public string LabelCalculate    => _rosetta.GetText(RbFile.Secondary, "view.secondaryscreen.calculate");
    public string LabelColTitle     => _rosetta.GetText(RbFile.Secondary, "view.secondaryscreen.col.title");
    public string LabelColDateTime  => _rosetta.GetText(RbFile.Secondary, "view.secondaryscreen.col.datetime");
    public string LabelColLocation  => _rosetta.GetText(RbFile.Secondary, "view.secondaryscreen.col.location");
    public string LabelSelect       => _rosetta.GetText(RbFile.Secondary, "view.secondaryscreen.select");
    public string LabelErrorNoNatal => _rosetta.GetText(RbFile.Secondary, "view.secondaryscreen.error.nonatal");
    public string LabelHelp         => _rosetta.GetText(RbFile.Secondary, "view.secondaryscreen.help");
    public string LabelCuspMethod   => _rosetta.GetText(RbFile.Secondary, "view.secondaryscreen.cuspmethod");
    public string LabelCuspNone      => _rosetta.GetText(RbFile.Localizable, SecondaryCuspMethods.None.LocalizedName());
    public string LabelCuspNaibod    => _rosetta.GetText(RbFile.Localizable, SecondaryCuspMethods.Naibod.LocalizedName());
    public string LabelCuspSolarArc  => _rosetta.GetText(RbFile.Localizable, SecondaryCuspMethods.SolarArc.LocalizedName());
    public string LabelCuspQuotidian => _rosetta.GetText(RbFile.Localizable, SecondaryCuspMethods.Quotidian.LocalizedName());
    public string LabelResultsHelp  => _rosetta.GetText(RbFile.Secondary, "view.secondaryresults.help");

    // Labels — dual wheel toolbar
    public string LabelWheelBlackWhite => _rosetta.GetText(RbFile.ChartWheel, IsBlackWhite ? ChartWheelKeys.ColorButton       : ChartWheelKeys.BlackWhiteButton);
    public string LabelWheelAspects    => _rosetta.GetText(RbFile.ChartWheel, HideAspects  ? ChartWheelKeys.ShowAspectsButton : ChartWheelKeys.NoAspectsButton);
    public string LabelWheelExport     => _rosetta.GetText(RbFile.ChartWheel, ChartWheelKeys.ExportButton);

    // Labels — results screen
    public string LabelResultsTitle   => _rosetta.GetText(RbFile.Secondary, "view.secondaryresults.title");
    public string LabelNoResults      => _rosetta.GetText(RbFile.Secondary, "view.secondaryresults.noresults");
    public string LabelTabPositions   => _rosetta.GetText(RbFile.Secondary, "view.secondaryresults.tab.positions");
    public string LabelTabMatches     => _rosetta.GetText(RbFile.Secondary, "view.secondaryresults.tab.matches");
    public string LabelTabMidpoints   => _rosetta.GetText(RbFile.Secondary, "view.secondaryresults.tab.midpoints");
    public string LabelTabDualWheel   => _rosetta.GetText(RbFile.Secondary, "view.secondaryresults.tab.dualwheel");
    public string LabelMidpointsRadixHeader      => _rosetta.GetText(RbFile.Secondary, "view.secondaryresults.midpoints.radixheader");
    public string LabelMidpointsProgressiveHeader => _rosetta.GetText(RbFile.Secondary, "view.secondaryresults.midpoints.secondaryheader");
    public string LabelMidpointsNoMatches        => _rosetta.GetText(RbFile.Secondary, "view.secondaryresults.midpoints.nomatches");
    public string LabelMidpointsColFactor1  => _rosetta.GetText(RbFile.RadixMidpoints, "midpoints.col.factor1");
    public string LabelMidpointsColFactor2  => _rosetta.GetText(RbFile.RadixMidpoints, "midpoints.col.factor2");
    public string LabelMidpointsColMidpoint => _rosetta.GetText(RbFile.RadixMidpoints, "midpoints.col.midpoint");
    public string LabelMidpointsColPlanet   => _rosetta.GetText(RbFile.RadixMidpoints, "midpoints.col.planet");
    public string LabelMidpointsColOrb      => _rosetta.GetText(RbFile.RadixMidpoints, "midpoints.col.orb");
    public string LabelMidpointsColExactness => _rosetta.GetText(RbFile.RadixMidpoints, "midpoints.col.exactness");
    public string LabelDial360 => _rosetta.GetText(RbFile.RadixMidpoints, "midpoints.dial.360");
    public string LabelDial90  => _rosetta.GetText(RbFile.RadixMidpoints, "midpoints.dial.90");
    public string LabelDial45  => _rosetta.GetText(RbFile.RadixMidpoints, "midpoints.dial.45");
    public string LabelColFactor      => _rosetta.GetText(RbFile.Secondary, "view.secondaryresults.col.factor");
    public string LabelColLongitude   => _rosetta.GetText(RbFile.Secondary, "view.secondaryresults.col.longitude");
    public string LabelColDeclination => _rosetta.GetText(RbFile.Secondary, "view.secondaryresults.col.declination");
    public string LabelCuspsHeader    => _cuspPositions is null
        ? string.Empty
        : $"{_rosetta.GetText(RbFile.Secondary, "view.secondaryresults.cuspsheader")} – {_rosetta.GetText(RbFile.Localizable, _cuspPositions.Method.LocalizedName())}";
    public string LabelMatchColOrb    => _rosetta.GetText(RbFile.Secondary, "view.secondaryresults.matches.col.orb");
    public string LabelMatchColExactness => _rosetta.GetText(RbFile.Secondary, "view.secondaryresults.matches.col.exactness");
    public string LabelNoMatches      => _rosetta.GetText(RbFile.Secondary, "view.secondaryresults.matches.nomatches");

    public SecondaryViewModel(
        ProgressiveOrchestrator orchestrator,
        IConfigContext configContext,
        IChartSession chartSession,
        IProgressiveSession progressiveSession,
        IHoroscopeRepository horoscopeRepository,
        EventsOrchestrator eventsOrchestrator,
        IRosetta rosetta)
    {
        _orchestrator        = orchestrator;
        _configContext       = configContext;
        _chartSession        = chartSession;
        _progressiveSession  = progressiveSession;
        _horoscopeRepository = horoscopeRepository;
        _eventsOrchestrator  = eventsOrchestrator;
        _rosetta             = rosetta;

        SelectedEvent = _progressiveSession.SelectedEvent;
        _progressiveSession.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(IProgressiveSession.SelectedEvent))
            {
                SelectedEvent = _progressiveSession.SelectedEvent;
                ClearResults();
                RebuildRows();
            }
        };

        _chartSession.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is nameof(IChartSession.Charts) or nameof(IChartSession.Selected))
            {
                OnPropertyChanged(nameof(Charts));
                OnPropertyChanged(nameof(HasCharts));
            }
        };

        if (_chartSession.Selected is not null)
            SelectedChart = _chartSession.Selected;
    }

    partial void OnSelectedChartChanged(NamedChart? value)
    {
        if (value is null) return;
        ClearResults();
        _ = LoadHoroscopeAsync();
    }

    public async Task LoadHoroscopeAsync()
    {
        if (SelectedChart is null) return;
        try
        {
            var all       = await _horoscopeRepository.FetchAllAsync();
            var horoscope = all.FirstOrDefault(h => h.Id == SelectedChart.HoroscopeId);
            _natalJulianDay = horoscope?
                .DateTimes
                .FirstOrDefault(dt => dt.IsPreferred)?
                .JulianDate;
            _radixChart = _chartSession.SelectedChart;
            if (horoscope is not null)
            {
                var events = await _eventsOrchestrator.EventsForHoroscopeAsync(horoscope.Id);
                _rawEvents = events.OrderBy(e => e.JulianDate).ToList();
            }
            else
            {
                _rawEvents = [];
            }
            RebuildRows();
            HasError = false;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            HasError     = true;
        }
    }

    public void SetEvents(IEnumerable<ChartEvent> events, FullChart? radixChart, double? natalJulianDay)
    {
        _radixChart     = radixChart;
        _natalJulianDay = natalJulianDay;
        _rawEvents      = events.OrderBy(e => e.JulianDate).ToList();
        ClearResults();
        RebuildRows();
    }

    public void SelectEvent(ChartEvent chartEvent)
    {
        _progressiveSession.Select(chartEvent);
        SelectedEvent = chartEvent;
        ClearResults();
        RebuildRows();
    }

    [RelayCommand(CanExecute = nameof(CanCalculate))]
    private void Calculate()
    {
        if (SelectedEvent is null) return;
        if (_natalJulianDay is null)
        {
            ErrorMessage = LabelErrorNoNatal;
            HasError     = true;
            return;
        }
        try
        {
            ErrorMessage = string.Empty;
            HasError     = false;

            var request = new ProgressiveCalcRequest(
                SelectedEvent.JulianDate,
                ProgressiveMethods.SecDir,
                NatalJulianDay: _natalJulianDay);

            _results = _orchestrator.ProgressivePositions(request);
            _cuspPositions = SelectedChart is null
                ? null
                : SecondaryCuspsCalculator.Calculate(
                    CuspMethod,
                    SelectedChart.Chart,
                    SelectedChart.Latitude,
                    SelectedChart.Longitude,
                    _configContext.ActiveConfig.CalculationConfig,
                    _natalJulianDay.Value,
                    SelectedEvent.JulianDate);
            BuildPositionRows();
            BuildMatchRows();
            BuildMidpointRows();
            BuildWheelData();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            HasError     = true;
        }
    }

    private bool CanCalculate() => SelectedEvent is not null;

    partial void OnSelectedEventChanged(ChartEvent? value)
    {
        CalculateCommand.NotifyCanExecuteChanged();
    }

    partial void OnCuspMethodChanged(SecondaryCuspMethods value) => ClearResults();

    [RelayCommand]
    private void ToggleBlackWhite()
    {
        IsBlackWhite = !IsBlackWhite;
    }

    [RelayCommand]
    private void ToggleAspects()
    {
        HideAspects = !HideAspects;
    }

    partial void OnIsBlackWhiteChanged(bool value)
    {
        OnPropertyChanged(nameof(Theme));
        OnPropertyChanged(nameof(LabelWheelBlackWhite));
    }

    partial void OnHideAspectsChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowAspects));
        OnPropertyChanged(nameof(LabelWheelAspects));
    }

    // ── Private helpers ──────────────────────────────────────────────────────

    private void ClearResults()
    {
        _results       = [];
        _cuspPositions = null;
        PositionRows.Clear();
        CuspRows = [];
        OnPropertyChanged(nameof(LabelCuspsHeader));
        SecondaryCuspLongitudes = [];
        MatchRows.Clear();
        RadixMidpointRows.Clear();
        ProgressiveMidpointRows.Clear();
        RadixMidpointMatches      = [];
        ProgressiveMidpointMatches = [];
        RadixPlotData    = WheelPlotData.Empty;
        TransitPlotItems = [];
    }

    private void RebuildRows()
    {
        var selectedId = SelectedEvent?.Id;
        EventRows = new ObservableCollection<EventRow>(
            _rawEvents.Select((e, i) => new EventRow(
                e, i,
                e.Id == selectedId,
                LabelSelect, string.Empty, string.Empty, _rosetta)));
    }

    private void BuildPositionRows()
    {
        var rows = _results
            .OrderBy(kvp => kvp.Key.StandardIndex())
            .Select((kvp, i) => new TransitPositionRow(kvp.Key, kvp.Value, i))
            .ToList();
        PositionRows = new ObservableCollection<TransitPositionRow>(rows);

        var cuspRows = new List<TransitPositionRow>();
        if (_cuspPositions is not null)
        {
            cuspRows.Add(new TransitPositionRow(Factors.Ascendant, _cuspPositions.Ascendant, 0));
            cuspRows.Add(new TransitPositionRow(Factors.Mc, _cuspPositions.Mc, 1));
            cuspRows.AddRange(_cuspPositions.Cusps.Select((position, i) =>
                new TransitPositionRow((i + 1).ToString(), false, position, i + 2)));
        }
        CuspRows = new ObservableCollection<TransitPositionRow>(cuspRows);
        OnPropertyChanged(nameof(LabelCuspsHeader));
    }

    /// <summary>Secondary positions used for aspects with the radix and for the dual wheel: the factors plus
    /// the progressed Ascendant and MC. The other progressed cusps are not used for aspects.</summary>
    private Dictionary<Factors, ProgressivePosition> AspectPositions()
    {
        var positions = new Dictionary<Factors, ProgressivePosition>(_results);
        if (_cuspPositions is not null)
        {
            positions[Factors.Ascendant] = _cuspPositions.Ascendant;
            positions[Factors.Mc]        = _cuspPositions.Mc;
        }
        return positions;
    }

    private void BuildWheelData()
    {
        if (_radixChart is null) return;
        var config = _configContext.ActiveConfig;
        RadixPlotData = WheelPlotDataBuilder.Build(_radixChart, config);

        var ascLong = _radixChart.HousePositions.Ascendant.Longitude;
        var drawnFactors = config.FactorConfig.DrawnFactors();
        TransitPlotItems = AspectPositions()
            .Where(kvp => drawnFactors.Contains(kvp.Key))
            .Select(kvp => new WheelPlotItem(
                Factor:            kvp.Key,
                Glyph:             GlyphSelector.GetGlyphForFactor(kvp.Key),
                EclipticLongitude: kvp.Value.Longitude,
                MundaneAngle:      WheelGeometry.MundaneAngle(kvp.Value.Longitude, ascLong),
                PlotAngle:         WheelGeometry.MundaneAngle(kvp.Value.Longitude, ascLong),
                PositionText:      $"{(int)(kvp.Value.Longitude % 30)}°{(int)(kvp.Value.Longitude % 30 * 60) % 60:D2}'",
                SpeedType:         SpeedType.Direct))
            .ToArray();
        SecondaryCuspLongitudes = _cuspPositions?.Cusps.Select(c => c.Longitude).ToArray() ?? [];
    }

    private void BuildMatchRows()
    {
        if (_radixChart is null || _results.Count == 0)
        {
            MatchRows.Clear();
            return;
        }

        var config      = _configContext.ActiveConfig;
        var baseOrb     = config.ProgressionsConfig.SecondaryDirections.Orb;
        var parallelOrb = config.OrbConfig.ParallelOrb;

        var aspectPositions = AspectPositions();
        var aspects   = TransitAspectsOrchestrator.Calculate(
            aspectPositions, _radixChart, config.FactorConfig, config.AspectConfig, baseOrb);
        var parallels = TransitParallelsOrchestrator.Calculate(
            aspectPositions, _radixChart, config.FactorConfig, parallelOrb);

        var rows = new List<(double Orb, TransitMatchRow Row)>();

        foreach (var found in aspects)
        {
            var exactness = found.MaxOrb > 0
                ? Math.Max(0, Math.Min(100, (int)((1.0 - found.Orb / found.MaxOrb) * 100)))
                : 100;
            var totalMin = (int)(found.Orb * 60);
            var orbText  = $"{totalMin / 60}°{totalMin % 60:D2}'";
            rows.Add((found.Orb, new TransitMatchRow(
                GlyphSelector.GetGlyphForFactor(found.Factor1),
                GlyphSelector.GetGlyphForAspect(found.Aspect),
                GlyphSelector.GetGlyphForFactor(found.Factor2),
                orbText, exactness, 0)));
        }

        foreach (var found in parallels)
        {
            var exactness = found.MaxOrb > 0
                ? Math.Max(0, Math.Min(100, (int)((1.0 - found.Orb / found.MaxOrb) * 100)))
                : 100;
            var totalMin = (int)(found.Orb * 60);
            var orbText  = $"{totalMin / 60}°{totalMin % 60:D2}'";
            var matchGlyph = found.IsContraParallel ? "" : "";
            rows.Add((found.Orb, new TransitMatchRow(
                GlyphSelector.GetGlyphForFactor(found.Factor1),
                matchGlyph,
                GlyphSelector.GetGlyphForFactor(found.Factor2),
                orbText, exactness, 0)));
        }

        var reindexed = rows.OrderBy(r => r.Orb)
            .Select((r, i) => new TransitMatchRow(
                r.Row.TransitGlyph, r.Row.MatchGlyph, r.Row.RadixGlyph,
                r.Row.OrbText, int.Parse(r.Row.ExactnessText.TrimEnd('%')), i))
            .ToList();

        MatchRows = new ObservableCollection<TransitMatchRow>(reindexed);
    }

    private void BuildMidpointRows()
    {
        RadixMidpointRows.Clear();
        ProgressiveMidpointRows.Clear();

        if (_radixChart is null || _results.Count == 0)
        {
            RadixMidpointMatches      = [];
            ProgressiveMidpointMatches = [];
            return;
        }

        var config      = _configContext.ActiveConfig;
        var resultsDict = new Dictionary<Factors, ProgressivePosition>(_results);

        var radixMatches = MidpointsOrchestrator.RadixMidpointsOccupiedByProgressive(
            _radixChart, resultsDict, config.FactorConfig, config.OrbConfig, MidpointDialType);
        var progMatches = MidpointsOrchestrator.ProgressiveMidpointsOccupiedByRadix(
            _radixChart, resultsDict, config.FactorConfig, config.OrbConfig, MidpointDialType);

        RadixMidpointMatches      = radixMatches;
        ProgressiveMidpointMatches = progMatches;

        PopulateMidpointRowCollection(radixMatches, RadixMidpointRows);
        PopulateMidpointRowCollection(progMatches, ProgressiveMidpointRows);
    }

    private static void PopulateMidpointRowCollection(
        IEnumerable<MidpointMatch> matches,
        ObservableCollection<ProgressiveMidpointRow> rows)
    {
        var i = 0;
        foreach (var m in matches)
        {
            var (dms, sign, ok) = PositionInDegreesConversion.DoubleToDmsSign(m.MidpointPosition);
            var signGlyph = ok && sign.HasValue ? GlyphSelector.GetGlyphForSign(sign.Value) : "";
            var totalSec  = (int)(Math.Abs(m.ActualOrb) * 3600);
            var orbText   = $"{totalSec / 3600}°{totalSec % 3600 / 60:D2}'{totalSec % 60:D2}\"";
            var exactness = m.MaxOrb > 0
                ? Math.Max(0, Math.Min(100, (int)((1.0 - m.ActualOrb / m.MaxOrb) * 100)))
                : 100;
            rows.Add(new ProgressiveMidpointRow(
                GlyphSelector.GetGlyphForFactor(m.Factor1),
                GlyphSelector.GetGlyphForFactor(m.Factor2),
                dms, signGlyph,
                GlyphSelector.GetGlyphForFactor(m.MatchingFactor),
                orbText, $"{exactness}%", i++ % 2 == 0));
        }
    }

    partial void OnMidpointDialTypeChanged(MidpointDialType value) => BuildMidpointRows();
}
