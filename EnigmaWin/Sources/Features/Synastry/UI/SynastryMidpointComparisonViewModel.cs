// SynastryMidpointComparisonViewModel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.Input;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.AppShell.Navigation;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Midpoints;
using EnigmaWin.Sources.Features.Shared.Conversion;
using EnigmaWin.Sources.Features.Shared.Glyphs;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWin.Sources.Features.Synastry.UI;

/// <summary>Cross-chart midpoints between two selected charts: for chart A the midpoints
/// of chart B that are occupied by chart A's own factors, and vice versa.</summary>
public sealed class SynastryMidpointComparisonViewModel : INotifyPropertyChanged
{
    private readonly IRosetta _rosetta;
    private readonly SynastryModel _synastryModel;
    private readonly IConfigContext _configContext;

    private MidpointDialType _dialType = MidpointDialType.Dial360;

    public SynastryMidpointComparisonViewModel(IRosetta rosetta, SynastryModel synastryModel, IConfigContext configContext,
        INavigationService navigationService)
    {
        _rosetta       = rosetta;
        _synastryModel = synastryModel;
        _configContext = configContext;
        CloseCommand   = new RelayCommand(() => navigationService.NavigateDetail(AppRoutes.None));

        Rebuild();
    }

    /// <summary>Closes this screen; the detail pane becomes empty.</summary>
    public IRelayCommand CloseCommand { get; }

    public string HeaderNames => _synastryModel.ChartNames;
    public IReadOnlyList<CalculationConfig> HeaderConfigs => _synastryModel.ChartConfigs;

    public bool HasTwoCharts => _synastryModel.HasExactlyTwo;

    public string ChartAName { get; private set; } = string.Empty;
    public string ChartBName { get; private set; } = string.Empty;

    public IReadOnlyList<MidpointMatch> MatchesA { get; private set; } = [];
    public IReadOnlyList<MidpointMatch> MatchesB { get; private set; } = [];
    public List<SynastryMidpointRow> RowsA { get; private set; } = [];
    public List<SynastryMidpointRow> RowsB { get; private set; } = [];

    public bool HasMatchesA => MatchesA.Count > 0;
    public bool HasMatchesB => MatchesB.Count > 0;

    public MidpointDialType DialType
    {
        get => _dialType;
        set { _dialType = value; OnPropertyChanged(); Rebuild(); }
    }

    // ── Labels ────────────────────────────────────────────────────────────────

    public string LabelTitle       => T("view.synastry.results.title.midpointcomparison");
    public string LabelClose => T("view.synastry.results.close");
    public string LabelNoMatches   => T("view.synastry.midpointcomparison.nomatches");
    public string LabelColPartner1 => T("view.synastry.midpointcomparison.col.partner1");
    public string LabelColPartner2 => T("view.synastry.midpointcomparison.col.partner2");
    public string LabelColRadix    => T("view.synastry.midpointcomparison.col.radix");
    public string LabelDial360     => _rosetta.GetText(RbFile.RadixMidpoints, "midpoints.dial.360");
    public string LabelDial90      => _rosetta.GetText(RbFile.RadixMidpoints, "midpoints.dial.90");
    public string LabelDial45      => _rosetta.GetText(RbFile.RadixMidpoints, "midpoints.dial.45");
    public string LabelColMidpoint => _rosetta.GetText(RbFile.RadixMidpoints, "midpoints.col.midpoint");
    public string LabelColOrb      => _rosetta.GetText(RbFile.RadixMidpoints, "midpoints.col.orb");
    public string LabelHelp        => T("view.synastry.help.midpointcomparison");
    public string LabelExportPdf   => T("view.synastry.exportpdf");

    private void Rebuild()
    {
        if (!_synastryModel.HasExactlyTwo)
        {
            MatchesA = [];
            MatchesB = [];
            RowsA = [];
            RowsB = [];
            NotifyAll();
            return;
        }

        var chartA = _synastryModel.ChartA!;
        var chartB = _synastryModel.ChartB!;
        ChartAName = chartA.Name;
        ChartBName = chartB.Name;

        var config = _configContext.ActiveConfig;

        MatchesA = SynastryMidpointsOrchestrator.Midpoints(
            chartB.Chart, chartA.Chart, config.FactorConfig, config.OrbConfig, _dialType);
        MatchesB = SynastryMidpointsOrchestrator.Midpoints(
            chartA.Chart, chartB.Chart, config.FactorConfig, config.OrbConfig, _dialType);

        RowsA = BuildRows(MatchesA);
        RowsB = BuildRows(MatchesB);

        NotifyAll();
    }

    /// <summary>Rows in the standard order of the factors: by the two factors that form the midpoint, then by the
    /// factor that occupies it.</summary>
    public static List<SynastryMidpointRow> BuildRows(IEnumerable<MidpointMatch> matches)
    {
        var rows = new List<SynastryMidpointRow>();
        var i = 0;
        var ordered = matches
            .Select(m => m.Factor1.StandardIndex() <= m.Factor2.StandardIndex() ? m : m with { Factor1 = m.Factor2, Factor2 = m.Factor1 })
            .OrderBy(m => m.Factor1.StandardIndex())
            .ThenBy(m => m.Factor2.StandardIndex())
            .ThenBy(m => m.MatchingFactor.StandardIndex());
        foreach (var m in ordered)
        {
            var (dms, sign, ok) = PositionInDegreesConversion.DoubleToDmsSign(m.MidpointPosition);
            var signGlyph = ok && sign.HasValue ? GlyphSelector.GetGlyphForSign(sign.Value) : "";
            var totalSec  = (int)(Math.Abs(m.ActualOrb) * 3600);
            var orbText   = $"{totalSec / 3600}°{totalSec % 3600 / 60:D2}'{totalSec % 60:D2}\"";
            rows.Add(new SynastryMidpointRow(
                GlyphSelector.GetGlyphForFactor(m.Factor1),
                GlyphSelector.GetGlyphForFactor(m.Factor2),
                dms, signGlyph,
                GlyphSelector.GetGlyphForFactor(m.MatchingFactor),
                orbText, i++ % 2 == 0));
        }
        return rows;
    }

    private void NotifyAll()
    {
        OnPropertyChanged(nameof(HasTwoCharts));
        OnPropertyChanged(nameof(ChartAName));
        OnPropertyChanged(nameof(ChartBName));
        OnPropertyChanged(nameof(MatchesA));
        OnPropertyChanged(nameof(MatchesB));
        OnPropertyChanged(nameof(RowsA));
        OnPropertyChanged(nameof(RowsB));
        OnPropertyChanged(nameof(HasMatchesA));
        OnPropertyChanged(nameof(HasMatchesB));
    }

    private string T(string key) => _rosetta.GetText(RbFile.Synastry, key);

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
