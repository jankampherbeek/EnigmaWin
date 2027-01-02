// AnalysisExportDocuments.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using EnigmaWin.Sources.Features.ChartDrawing.UI;
using EnigmaWin.Sources.Features.ChartDrawing.WheelDrawing;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.AltZodiacStart.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Aspects.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Countings.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Enneagram.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.FixStars.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.HarmonicExactAspects.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.HarmonicOrbs.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Harmonics.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Lots.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Midpoints;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Midpoints.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Parans.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.VSP.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.ZodiacDivisions.UI;
using EnigmaWin.Sources.Features.Shared.Conversion;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWin.Sources.Features.Shared.UI;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.Export;

/// <summary>Creates the contents of the export for each analysis. The figures and tables have the same data and settings as
/// the ones on the screen.</summary>
public sealed partial class AnalysisExportDocuments(IRosetta rosetta)
{
    private const double WheelSize    = 1200;
    private const double WheelDisplay = 440;

    private static readonly ExportColumn NoHeader = new("");

    // ── Schemas and aspects ─────────────────────────────────────────────────

    /// <param name="grid">Creates a copy of the aspect grid on the screen.</param>
    public AnalysisExportDocument Aspects(RadixAspectsViewModel vm, Func<FrameworkElement> grid) =>
        Document("aspects", vm.LabelTitle,
        [
            new ExportFigure(vm.LabelGridTitle, grid),
            AspectTable(vm.LabelListTitle, vm.LabelFactor1, vm.LabelAspect, vm.LabelFactor2, vm.LabelOrb, vm.LabelExactness, vm.AspectRows)
        ]);

    /// <summary>The visible tab: the chart, or the aspect grid with the list of aspects.</summary>
    public AnalysisExportDocument HarmonicOrbs(HarmonicOrbsViewModel vm)
    {
        string[] details = [$"{vm.LabelOrbSection}: {vm.OrbDegrees}°{vm.OrbMinutes:D2}'"];
        if (vm.ShowAspects)
            return Document("harmonicorbs", vm.LabelTitle,
            [
                new ExportFigure(vm.LabelGridTitle, () =>
                {
                    var grid = new AspectGridControl();
                    grid.SetData(vm.GridFactors, vm.GridCells);
                    return grid;
                }),
                Table(vm.LabelListTitle,
                    [Center(vm.LabelColFactor1), Center(vm.LabelColAspect), Center(vm.LabelColFactor2), Right(vm.LabelColOrb), Right(vm.LabelColExactness)],
                    vm.AspectRows.Select(r => Row(r.Factor1Glyph, r.AspectGlyph, r.Factor2Glyph, r.OrbText, r.ExactnessText)))
            ], vm.LabelTabAspects, details);

        var plotData = vm.PlotData;
        return Document("harmonicorbs", vm.LabelTitle,
        [
            Wheel(() => new ChartWheelCanvas { DrawingType = vm.DrawingType, PlotData = plotData, Theme = vm.Theme, ShowAspects = true })
        ], vm.LabelTabChart, details);
    }

    public AnalysisExportDocument HarmonicExactAspects(HarmonicExactAspectsViewModel vm) =>
        Document("harmonicexactaspects", vm.LabelTitle,
        [
            Table("", [Right(vm.LabelColHarmonic), Center(vm.LabelColAspect), Right(vm.LabelColOrb)],
                vm.Rows.Select(r => Row(r.HarmonicText, $"{r.Factor1Glyph}   {r.AspectGlyph}   {r.Factor2Glyph}", r.OrbText)))
        ], details:
        [
            Settings(
                vm.IncludeAscendant ? vm.LabelIncludeAscendant : "",
                vm.IncludeMc ? vm.LabelIncludeMc : "",
                vm.UseMajorAspects ? vm.LabelMajorAspects : vm.LabelConfiguredAspects,
                $"{vm.LabelMaxHarmonic}: {vm.MaxHarmonic}")
        ]);

    public AnalysisExportDocument Countings(CountingsViewModel vm)
    {
        ExportTable Counts(string title, IEnumerable<CountingsViewModel.CountingsRow> rows) =>
            Table(title, [NoHeader, Right(vm.LabelColCount)], rows.Select(r => Row(r.Name, $"{r.Count}")));

        ExportFigure Chart(string title, IReadOnlyList<CountingsViewModel.CountingsRow> rows) =>
            new(title, () => new DonutChart(rows.Select(r => (r.Name, (double)r.Count, CountingsColors.ForGroup(r.Group)))));

        return Document("countings", vm.LabelTitle,
        [
            Counts(vm.LabelElementsTitle, vm.ElementsCounts),
            Chart(vm.LabelElementsChartTitle, [.. vm.ElementsCounts]),
            Counts(vm.LabelCrossesTitle, vm.CrossesCounts),
            Chart(vm.LabelCrossesChartTitle, [.. vm.CrossesCounts])
        ]);
    }

    // ── Midpoints ───────────────────────────────────────────────────────────

    public AnalysisExportDocument AllMidpoints(AllMidpointsViewModel vm) =>
        Document("midpoints", vm.LabelTitle,
        [
            Table("", [new(vm.LabelFactor1), new(vm.LabelFactor2), new(vm.LabelPosition)],
                vm.MidpointRows.Select(r => Row(r.Glyph1, r.Glyph2, Position(r.PositionDms, r.SignGlyph))))
        ], part: rosetta.GetText(RbFile.RadixMidpoints, "midpoints.btn.allmidpoints"));

    /// <param name="dial">Name of the selected dial.</param>
    public AnalysisExportDocument OccupiedMidpoints(OccupiedMidpointsViewModel vm, string dial)
    {
        // One figure for each row of trees, so the trees can be divided over pages.
        const int treesInRow = 7;
        const double treeWidth = 84;
        var trees = vm.Matches.Select(m => m.MatchingFactor).Distinct().Chunk(treesInRow).Select(factors =>
        {
            var matches = vm.Matches.Where(m => factors.Contains(m.MatchingFactor)).ToList();
            return new ExportFigure("", () => new MidpointTreePanelControl { Matches = matches }, Width: treesInRow * treeWidth + 1);
        });
        return Document("midpoints", vm.LabelTitle,
        [
            .. trees,
            Table("",
                [new(vm.LabelFactor1), new(vm.LabelFactor2), new(vm.LabelMidpoint), new(vm.LabelPlanet), Right(vm.LabelOrb), Right(vm.LabelExactness)],
                vm.MatchRows.Select(r => Row(r.Glyph1, r.Glyph2, Position(r.MidpointDms, r.MidpointSignGlyph), r.PlanetGlyph, r.OrbText, r.ExactnessText)))
        ], part: rosetta.GetText(RbFile.RadixMidpoints, "midpoints.btn.occupiedmidpoints"), details: [dial]);
    }

    // ── Harmonics ───────────────────────────────────────────────────────────

    public AnalysisExportDocument AllHarmonics(HarmonicsScreenViewModel vm) =>
        HarmonicsPart(vm, vm.LabelBtnAllHarmonics, vm.AllHarmonicsViewModel.LabelTitle, HarmonicPositions(vm.AllHarmonicsViewModel));

    public AnalysisExportDocument HarmonicMatches(HarmonicsScreenViewModel vm)
    {
        var matches = vm.MatchesViewModel;
        return HarmonicsPart(vm, vm.LabelBtnMatches, matches.LabelTitle,
            Table("", [new(matches.LabelRadixFactor), new(matches.LabelHarmonicFactor), Right(matches.LabelOrb), Right(matches.LabelExactness)],
                matches.MatchRows.Select(r => Row(r.RadixGlyph, r.HarmonicGlyph, r.OrbText, r.ExactnessText))));
    }

    public AnalysisExportDocument HarmonicAspects(HarmonicsScreenViewModel vm)
    {
        var aspects = vm.AspectsViewModel;
        return HarmonicsPart(vm, vm.LabelBtnAspects, aspects.LabelTitle,
            AspectTable("", aspects.LabelFactor1, aspects.LabelAspect, aspects.LabelFactor2, aspects.LabelOrb, aspects.LabelExactness, aspects.AspectRows));
    }

    public AnalysisExportDocument HarmonicDrawing(HarmonicsScreenViewModel vm)
    {
        var drawing = vm.DrawingViewModel;
        return HarmonicsPart(vm, vm.LabelBtnDrawing, drawing.LabelTitle,
            Wheel(() => new HarmonicsWheelCanvas { PlotData = drawing.PlotData, Theme = drawing.Theme, ShowAspects = drawing.ShowAspects }),
            HarmonicPositions(vm.AllHarmonicsViewModel));
    }

    private AnalysisExportDocument HarmonicsPart(HarmonicsScreenViewModel vm, string part, string title, params ExportSection[] sections) =>
        Document("harmonics", title, sections, part, [$"{vm.LabelHarmonicNumber.TrimEnd(':', ' ')}: {DecimalFormat.Trimmed(vm.Harmonic, 6)}"]);

    private static ExportTable HarmonicPositions(AllHarmonicsViewModel vm) =>
        Table("", [new(vm.LabelFactor), new(vm.LabelPosition)],
            vm.Rows.Select(r => Row(r.FactorGlyph, Position(r.PositionDms, r.SignGlyph))));

    // ── Zodiac ──────────────────────────────────────────────────────────────

    public AnalysisExportDocument ZodiacDivisions(ZodiacDivisionsViewModel vm) =>
        Document("zodiacdivisions", vm.LabelTitle,
        [
            Wheel(() => new ZodiacDivisionsWheelCanvas
            {
                DrawingType = vm.DrawingType, PlotData = vm.PlotData, Marks = vm.Marks, Theme = vm.Theme, ShowAspects = vm.ShowAspects
            }),
            Table("",
                [NoHeader, new(vm.LabelColPosition), Center(vm.LabelColSign), Center(vm.LabelColDecan), Center(vm.LabelColDodecat), Center(vm.LabelColBound)],
                vm.Rows.Select(r => Row(r.FactorGlyph, r.PositionDms, r.SignGlyph, r.DecanGlyph, r.DodecatGlyph, r.BoundGlyph)))
        ], details: [vm.SelectionsText]);

    public AnalysisExportDocument AltZodiacStart(AltZodiacStartViewModel vm) =>
        Document("altzodiacstart", vm.LabelTitle,
        [
            Wheel(() => new AltZodiacStartWheelCanvas
            {
                DrawingType = vm.DrawingType, PlotData = vm.PlotData, ZodiacStartLongitude = vm.ZodiacStartLongitude,
                Theme = vm.Theme, ShowAspects = vm.ShowAspects
            }),
            Table("", [NoHeader, new(vm.LabelColOriginal), new(vm.LabelColShifted)],
                vm.Rows.Select(r => Row(r.FactorGlyph, Position(r.OriginalDms, r.OriginalSignGlyph), Position(r.ShiftedDms, r.ShiftedSignGlyph))))
        ], details: [$"{vm.LabelStartFactor.TrimEnd(':', ' ')}: {vm.StartFactorName}"]);

    // ── Other techniques ────────────────────────────────────────────────────

    public AnalysisExportDocument Lots(LotsViewModel vm) =>
        Document("lots", vm.LabelTitle,
        [
            Table("", [new(vm.LabelColName), Right(vm.LabelColPosition), NoHeader],
                vm.Rows.Select(r => Row(r.Name, r.PositionText, r.SignGlyph)))
        ], details: [vm.UseSect ? vm.LabelUseSect : ""]);

    /// <summary>The visible tab: the figure with the strengths, or the details.</summary>
    public AnalysisExportDocument Enneagram(EnneagramViewModel vm)
    {
        string[] details =
        [
            Settings(
                vm.IncludeHouses ? vm.LabelIncludeHouses : "",
                vm.CountPlutoTwice ? vm.LabelCountPluto : "",
                vm.UseUpdated ? vm.LabelUseUpdated : "")
        ];
        if (vm.ShowDetails)
            return Document("enneagram", vm.LabelTitle,
            [
                Table("", [new(vm.LabelColFactor), new(vm.LabelColPosition), NoHeader, .. Enumerable.Range(1, 9).Select(n => Right($"{n}"))],
                    vm.DetailRows.Select(r => Row(
                    [
                        r.FactorName, r.PositionType, $"{r.Position}",
                        .. new[] { r.F1, r.F2, r.F3, r.F4, r.F5, r.F6, r.F7, r.F8, r.F9 }.Select(f => DecimalFormat.Fixed(f, 2))
                    ])))
            ], vm.LabelBtnDetails, details);

        return Document("enneagram", vm.LabelTitle,
        [
            new ExportFigure("", () => new EnneagramCanvas { Circles = vm.Circles, Lines = vm.Lines }, 800, 700, WheelDisplay),
            Table("", [new(vm.LabelColType), new(vm.LabelColName), Right(vm.LabelColStrength)],
                vm.TypeRows.Select(r => Row($"{r.Type}", r.Name, DecimalFormat.Fixed(r.Strength, 4))))
        ], vm.LabelBtnOverview, details);
    }

    public AnalysisExportDocument Vsp(VspViewModel vm)
    {
        var positions = vm.VspPositions.ToList();
        return Document("vsp", vm.LabelTitle,
        [
            Wheel(() => new VspWheelCanvas
            {
                DrawingType = vm.DrawingType, RadixData = vm.PlotData, VspPositions = positions, HeadLongitude = vm.HeadLongitude,
                OriginalAscLongitude = vm.OriginalAscLongitude, Theme = vm.Theme
            }),
            Table("", [new(vm.LabelColSeq), new(vm.LabelColName), new(vm.LabelColPhen), new(vm.LabelColDate), new(vm.LabelColLon)],
                positions.Select(p => Row($"{p.SequenceId}", p.Name, p.PhenomenonText, p.DateTimeText, Position(p.LongitudeText, p.SignGlyph))))
        ], caption: ChartCaption.FromSession(basis: ChartConfigBasis.Geocentric));
    }

    public AnalysisExportDocument FixStars(FixStarsViewModel vm, bool matches) => matches
        ? Document("fixstars", vm.LabelTitle,
        [
            Table("", [new(vm.LabelColName), Center(vm.LabelColFactor), new(vm.LabelColType), Right(vm.LabelColOrb)],
                vm.MatchRows.Select(r => Row(r.StarName, r.FactorGlyph, r.MatchType, r.Orb)))
        ], vm.LabelTabMatches, [$"{vm.LabelOrbSection}: {vm.OrbDeg}°{vm.OrbMin:D2}'"])
        : Document("fixstars", vm.LabelTitle,
        [
            Table("", [new(vm.LabelColName), new(vm.LabelColLongitude), Right(vm.LabelColLatitude), Right(vm.LabelColDeclination)],
                vm.PositionRows.Select(r => Row(r.DisplayName, Position(r.LongitudeDms, r.LongitudeGlyph), r.Latitude, r.Declination)))
        ], vm.LabelTabPositions);

    public AnalysisExportDocument Parans(ParansViewModel vm, bool matches) => matches
        ? Document("parans", vm.LabelTitle,
        [
            Table("",
                [NoHeader, new(vm.LabelColBody1), new(vm.LabelColType1), Right(vm.LabelColTime),
                 NoHeader, new(vm.LabelColBody2), new(vm.LabelColType2), Right(vm.LabelColTime), Right(vm.LabelColOrb)],
                vm.MatchRows.Select(r => Row(r.Body1Glyph, r.Body1Name, r.Type1, r.Time1, r.Body2Glyph, r.Body2Name, r.Type2, r.Time2, r.Orb)))
        ], vm.LabelTabMatches, [$"{vm.LabelOrbSection}: {vm.OrbMin}m {vm.OrbSec:D2}s"])
        : Document("parans", vm.LabelTitle,
        [
            Table("",
                [NoHeader, new(vm.LabelColName), Right(vm.LabelColRising), Right(vm.LabelColSetting), Right(vm.LabelColCulmination), Right(vm.LabelColAntiCulm)],
                vm.PositionRows.Select(r => Row(r.BodyGlyph, r.BodyName, r.Rising, r.Setting, r.Culmination, r.AntiCulmination)))
        ], vm.LabelTabPositions);

    // ── Shared ──────────────────────────────────────────────────────────────

    /// <param name="key">Last part of the key for the name of the analysis, as used for the buttons that open it.</param>
    private AnalysisExportDocument Document(string key, string title, IReadOnlyList<ExportSection> sections, string part = "",
        IReadOnlyList<string>? details = null, ChartCaption? caption = null) =>
        new(rosetta.GetText(RbFile.RadixAnalysis, $"analysis.btn.{key}"), part, title, caption ?? ChartCaption.FromSession(), details ?? [], sections);

    private static ExportFigure Wheel(Func<FrameworkElement> create) => new("", create, WheelSize, WheelSize, WheelDisplay);

    private static ExportTable AspectTable(string heading, string factor1, string aspect, string factor2, string orb, string exactness,
        IEnumerable<RadixAspectsModel.AspectRow> rows) =>
        Table(heading, [NoHeader, new(factor1), NoHeader, new(aspect), NoHeader, new(factor2), Right(orb), Right(exactness)],
            rows.Select(r => Row(r.Factor1Glyph, r.Factor1Name, r.AspectGlyph, r.AspectName, r.Factor2Glyph, r.Factor2Name, r.OrbText, r.ExactnessText)));

    private static ExportTable Table(string heading, IReadOnlyList<ExportColumn> columns, IEnumerable<IReadOnlyList<string>> rows) =>
        new(heading, columns, rows.ToList());

    private static IReadOnlyList<string> Row(params string[] cells) => cells;

    private static ExportColumn Right(string header) => new(header, ExportAlign.Right);

    private static ExportColumn Center(string header) => new(header, ExportAlign.Center);

    private static string Position(string dms, string signGlyph) => $"{dms} {signGlyph}";

    /// <summary>Joins the settings that are not empty.</summary>
    private static string Settings(params string[] settings) =>
        string.Join(ChartConfigSummary.Separator, settings.Where(s => s.Length > 0));
}
