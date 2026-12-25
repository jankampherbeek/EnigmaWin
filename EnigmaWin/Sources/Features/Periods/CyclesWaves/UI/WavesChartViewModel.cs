// WavesChartViewModel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using CommunityToolkit.Mvvm.Input;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Shared.Conversion;
using EnigmaWin.Sources.Features.Periods;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using ScottPlot.WPF;

namespace EnigmaWin.Sources.Features.Periods.CyclesWaves.UI;

public sealed class WavesChartViewModel : INotifyPropertyChanged
{
    private readonly IRosetta  _rosetta;
    private readonly WavesModel _model;

    private bool _showChart = true;
    private bool _showDms   = true;

    private static readonly Dictionary<Factors, System.Drawing.Color> FactorColor = new()
    {
        [Factors.Jupiter] = System.Drawing.Color.SteelBlue,
        [Factors.Saturn]  = System.Drawing.Color.OrangeRed,
        [Factors.Uranus]  = System.Drawing.Color.SeaGreen
    };

    public WavesChartViewModel(IRosetta rosetta, WavesModel model)
    {
        _rosetta = rosetta;
        _model   = model;

        ShowChartCommand   = new RelayCommand(() => { ShowChart = true; });
        ShowTableCommand   = new RelayCommand(() => { ShowChart = false; });
        ExportCsvCommand   = new RelayCommand(() => ExportRequested?.Invoke(this, EventArgs.Empty));
        ExportPngCommand   = new RelayCommand(() => ExportPngRequested?.Invoke(this, EventArgs.Empty));
        ToggleDmsCommand   = new RelayCommand(() => ShowDms = !ShowDms);

        _model.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(WavesModel.HasResults)
                               or nameof(WavesModel.AllResults)
                               or nameof(WavesModel.SelectedFactors))
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    OnPropertyChanged(nameof(HasResults));
                    OnPropertyChanged(nameof(TableRows));
                    OnPropertyChanged(nameof(ColumnHeaders));
                    OnPropertyChanged(nameof(PlotActions));
                });
            }
        };
    }

    public IRelayCommand ShowChartCommand { get; }
    public IRelayCommand ShowTableCommand { get; }
    public IRelayCommand ExportCsvCommand { get; }
    public IRelayCommand ExportPngCommand { get; }
    public IRelayCommand ToggleDmsCommand { get; }

    public event EventHandler? ExportRequested;
    public event EventHandler? ExportPngRequested;

    public bool HasResults => _model.HasResults;

    public bool ShowChart
    {
        get => _showChart;
        set { _showChart = value; OnPropertyChanged(); OnPropertyChanged(nameof(ShowTable)); OnPropertyChanged(nameof(TableRows)); }
    }

    public bool ShowTable => !_showChart;

    public bool ShowDms
    {
        get => _showDms;
        set
        {
            _showDms = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(LabelFormatToggle));
            OnPropertyChanged(nameof(TableRows));
        }
    }

    public Action<WpfPlot>? PlotActions => BuildPlotAction(0);

    public void ApplyPlot(WpfPlot plot) => BuildPlotAction(plot.ActualWidth)?.Invoke(plot);

    private Action<WpfPlot>? BuildPlotAction(double widthHint)
    {
        if (!_model.HasResults) return plot => { plot.Reset(); plot.Refresh(); };

        var factors = _model.SelectedFactors.ToList();
        var results = _model.AllResults
            .Where(kv => factors.Contains(kv.Key))
            .ToDictionary(kv => kv.Key, kv => kv.Value.ToList());

        var allJds = results.Values.SelectMany(s => s.Select(p => p.JulianDay));
        var spanDays = allJds.Any() ? allJds.Max() - allJds.Min() : 365;

        return plot =>
        {
            plot.Reset();
            // Numeric tick labels use the decimal separator of the UI language.
            plot.Plot.Axes.Left.TickGenerator = new ScottPlot.TickGenerators.NumericAutomatic { LabelFormatter = DecimalFormat.AxisLabel };
            var widthPx = widthHint > 0 ? widthHint : plot.ActualWidth;
            var dateAxis = plot.Plot.Axes.DateTimeTicksBottom();
            dateAxis.TickGenerator = PickTickInterval(spanDays, widthPx);
            dateAxis.TickLabelStyle.Rotation = -90;
            dateAxis.TickLabelStyle.Alignment = ScottPlot.Alignment.UpperRight;
            dateAxis.MinimumSize = 80;

            foreach (var factor in factors)
            {
                if (!results.TryGetValue(factor, out var series) || series.Count == 0) continue;
                var color = FactorColor.TryGetValue(factor, out var c)
                    ? ScottPlot.Color.FromColor(c) : ScottPlot.Colors.Gray;
                var xs = series.Select(p => JdToDateTime(p.JulianDay).ToOADate()).ToArray();
                var ys = series.Select(p => p.WaveValue).ToArray();
                var scatter = plot.Plot.Add.Scatter(xs, ys, color);
                scatter.LegendText = _rosetta.GetText(RbFile.Localizable, factor.LocalizedName());
                scatter.LineWidth  = 1.5f;
                scatter.MarkerSize = 0;
            }

            plot.Plot.ShowLegend();
            plot.Refresh();
        };
    }

    public List<string> ColumnHeaders =>
        _model.SelectedFactors
            .Select(f => _rosetta.GetText(RbFile.Localizable, f.LocalizedName()))
            .ToList();

    /// <summary>The rows of the table; empty while the chart is shown, so they are only built when needed.</summary>
    public List<WavesTableRow> TableRows => _showChart ? [] : BuildTableRows();

    private List<WavesTableRow> BuildTableRows()
    {
        if (_model.AllResults.Count == 0) return [];

        var allJds = _model.AllResults.Values
            .SelectMany(s => s.Select(p => p.JulianDay))
            .Distinct().OrderBy(j => j).ToList();

        var lookup = _model.AllResults.ToDictionary(
            kv => kv.Key,
            kv => kv.Value.ToDictionary(p => p.JulianDay, p => p.WaveValue));

        return allJds.Select(jd =>
        {
            var values = _model.SelectedFactors
                .Select(f => lookup.TryGetValue(f, out var d) && d.TryGetValue(jd, out var v) ? v : (double?)null)
                .ToList();
            return new WavesTableRow(JdToDateString(jd), jd, values, _showDms);
        }).ToList();
    }

    public string LabelTabChart     => T("view.waves.tab.chart");
    public string LabelTabPositions => T("view.waves.tab.positions");
    public string LabelNoResults    => T("view.waves.chart.noresults");
    public string LabelExportPng    => T("view.waves.chart.export");
    public string LabelExportCsv    => T("view.waves.positions.export");
    public string LabelDate         => T("view.waves.chart.date");
    public string LabelJulianDay    => T("view.waves.positions.julianday");
    public string LabelFactsheet    => T("shared.btn.factsheet");
    public string LabelFormatToggle => _showDms
        ? T("view.waves.positions.format.decimal")
        : T("view.waves.positions.format.dms");

    public string BuildCsv()
    {
        var rows    = BuildTableRows();
        var headers = ColumnHeaders;
        var sb      = new StringBuilder();
        sb.Append(CsvEscape(LabelDate)).Append(',').Append(CsvEscape(LabelJulianDay));
        foreach (var h in headers) sb.Append(',').Append(CsvEscape(h));
        sb.AppendLine();
        foreach (var row in rows)
        {
            sb.Append(CsvEscape(row.DateText)).Append(',').Append(CsvEscape(DecimalFormat.Fixed(row.JulianDay, 4)));
            foreach (var v in row.Values)
                sb.Append(',').Append(v.HasValue ? CsvEscape(FormatValue(v.Value)) : string.Empty);
            sb.AppendLine();
        }
        return sb.ToString();
    }

    private string FormatValue(double v) =>
        _showDms ? PositionInDegreesConversion.DoubleToDms(v) : DecimalFormat.Fixed(v, 4);

    private static string CsvEscape(string s) =>
        s.Contains(',') || s.Contains('"') || s.Contains('\n')
            ? $"\"{s.Replace("\"", "\"\"")}\"" : s;

    private static DateTime JdToDateTime(double jd) =>
        new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(jd - 2440587.5);

    private static string JdToDateString(double jd) => JdToDateTime(jd).ToString("yyyy/MM/dd");

    private string T(string key) => _rosetta.GetText(RbFile.Localizable, key);

    private static DateTickGenerator PickTickInterval(double spanDays, double widthPx)
    {
        const double minTickSpacingPx = 80;
        var maxTicks = Math.Max(2, (int)(widthPx / minTickSpacingPx));

        (ScottPlot.TickGenerators.ITimeUnit maj, int majN,
         ScottPlot.TickGenerators.ITimeUnit min, int minN,
         Func<DateTime, DateTime> snap)[] ladder =
        [
            (new ScottPlot.TickGenerators.TimeUnits.Day(),    1,  new ScottPlot.TickGenerators.TimeUnits.Day(),    1,  dt => dt.Date),
            (new ScottPlot.TickGenerators.TimeUnits.Day(),    7,  new ScottPlot.TickGenerators.TimeUnits.Day(),    1,  dt => dt.Date.AddDays(-(int)dt.DayOfWeek)),
            (new ScottPlot.TickGenerators.TimeUnits.Day(),   14,  new ScottPlot.TickGenerators.TimeUnits.Day(),    7,  dt => dt.Date.AddDays(-(int)dt.DayOfWeek)),
            (new ScottPlot.TickGenerators.TimeUnits.Month(),  1,  new ScottPlot.TickGenerators.TimeUnits.Day(),    7,  dt => new DateTime(dt.Year, dt.Month, 1)),
            (new ScottPlot.TickGenerators.TimeUnits.Month(),  2,  new ScottPlot.TickGenerators.TimeUnits.Month(),  1,  dt => new DateTime(dt.Year, dt.Month, 1)),
            (new ScottPlot.TickGenerators.TimeUnits.Month(),  3,  new ScottPlot.TickGenerators.TimeUnits.Month(),  1,  dt => new DateTime(dt.Year, dt.Month, 1)),
            (new ScottPlot.TickGenerators.TimeUnits.Month(),  6,  new ScottPlot.TickGenerators.TimeUnits.Month(),  1,  dt => new DateTime(dt.Year, dt.Month, 1)),
            (new ScottPlot.TickGenerators.TimeUnits.Year(),   1,  new ScottPlot.TickGenerators.TimeUnits.Month(),  3,  dt => new DateTime(dt.Year, 1, 1)),
            (new ScottPlot.TickGenerators.TimeUnits.Year(),   2,  new ScottPlot.TickGenerators.TimeUnits.Month(),  6,  dt => new DateTime(dt.Year, 1, 1)),
            (new ScottPlot.TickGenerators.TimeUnits.Year(),   5,  new ScottPlot.TickGenerators.TimeUnits.Year(),   1,  dt => new DateTime(dt.Year, 1, 1)),
            (new ScottPlot.TickGenerators.TimeUnits.Year(),  10,  new ScottPlot.TickGenerators.TimeUnits.Year(),   2,  dt => new DateTime(dt.Year, 1, 1)),
            (new ScottPlot.TickGenerators.TimeUnits.Year(),  20,  new ScottPlot.TickGenerators.TimeUnits.Year(),   5,  dt => new DateTime(dt.Year, 1, 1)),
        ];

        double[] daysPerStep = [1, 7, 14, 30, 60, 91, 182, 365, 730, 1825, 3650, 7300];

        for (var i = 0; i < ladder.Length; i++)
        {
            if (spanDays / daysPerStep[i] <= maxTicks)
            {
                var (maj, majN, min, minN, snap) = ladder[i];
                return new DateTickGenerator(maj, majN, min, minN, snap);
            }
        }

        var last = ladder[^1];
        return new DateTickGenerator(last.maj, last.majN, last.min, last.minN, last.snap);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class WavesTableRow(string dateText, double julianDay, List<double?> values, bool showDms)
{
    public string        DateText  { get; } = dateText;
    public double        JulianDay { get; } = julianDay;
    public List<double?> Values    { get; } = values;

    public string FormattedJd => DecimalFormat.Fixed(JulianDay, 4);
    public List<string> FormattedValues => Values
        .Select(v => v.HasValue
            ? (showDms ? PositionInDegreesConversion.DoubleToDms(v.Value) : DecimalFormat.Fixed(v.Value, 4))
            : "—")
        .ToList();
}
