// AnalysisExportDocuments.Declinations.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Linq;
using System.Windows;
using EnigmaWin.Sources.Features.ChartDrawing;
using EnigmaWin.Sources.Features.ChartDrawing.UI;
using EnigmaWin.Sources.Features.ChartDrawing.WheelDrawing;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Declinations.UI;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.Export;

public sealed partial class AnalysisExportDocuments
{
    public AnalysisExportDocument AllDeclinations(AllDeclinationsViewModel vm) =>
        DeclinationsPart("all", vm.LabelTitle,
            new ExportFigure("", () => new DeclStripCanvas
            {
                Items = vm.StripItems, Obliquity = vm.Obliquity, IsBlackWhite = vm.IsBlackWhite
            }, 330, 600, 200),
            Table("", [new(vm.LabelColFactor), new(vm.LabelColLongitude), Right(vm.LabelColDeclination)],
                vm.Rows.Select(r => Row(r.FactorGlyph, Position(r.LongitudeDms, r.SignGlyph), r.DeclinationDms))));

    public AnalysisExportDocument DeclinationParallels(DeclinationParallelsViewModel vm) =>
        DeclinationsPart("parallels", vm.LabelTitle,
            Table("",
                [new(vm.LabelFactor1), Right(vm.LabelDecl1), Center(vm.LabelType), new(vm.LabelFactor2), Right(vm.LabelDecl2), Right(vm.LabelOrb), Right(vm.LabelExactness)],
                vm.Rows.Select(r => Row(r.Glyph1, r.Decl1, r.TypeGlyph, r.Glyph2, r.Decl2, r.OrbText, r.ExactnessText))));

    public AnalysisExportDocument DeclinationEquivalents(DeclinationLongEquivalentsViewModel vm)
    {
        var (data, canvasType) = vm.ExportWheel;
        return DeclinationsPart("equivalents", vm.LabelTitle,
            Wheel(() => WheelElement(canvasType, data, vm.Theme, vm.ShowAspects)),
            Table("", [new(vm.LabelColFactor), new(vm.LabelColLon), new(vm.LabelColEquiv), Right(vm.LabelColCoDecl)],
                vm.Rows.Select(r => Row(r.FactorGlyph, Position(r.LongitudeDms, r.LongitudeSignGlyph), Position(r.EquivDms, r.EquivSignGlyph), r.CoDeclDms))));
    }

    public AnalysisExportDocument DeclinationDiagram(DeclinationDiagramViewModel vm) =>
        DeclinationsPart("diagram", vm.LabelTitle,
            new ExportFigure("", () => new DeclDiagramCanvas
            {
                Items = vm.DiagramItems, Obliquity = vm.Obliquity, IsBlackWhite = vm.IsBlackWhite, ShowPositionLines = vm.ShowPositionLines
            }, 1000, 800, 523),
            Table("", [new(vm.LabelColFactor), new(vm.LabelColLongitude), Right(vm.LabelColDeclination)],
                vm.Rows.Select(r => Row(r.FactorGlyph, Position(r.LongitudeDms, r.SignGlyph), r.DeclinationDms))));

    public AnalysisExportDocument DeclinationMidpoints(DeclinationMidpointsViewModel vm) =>
        DeclinationsPart("midpoints", vm.LabelTitle,
            new ExportFigure("", () => new DeclArcCanvas
            {
                Items = vm.ArcItems, NorthLabel = vm.LabelNorth, SouthLabel = vm.LabelSouth, Orb = vm.OrbDeg
            }, 1200, 923, 480),
            Table("",
                [new(vm.LabelF1), new(vm.LabelF2), Right(vm.LabelMidpoint), Center(vm.LabelOccupant), Right(vm.LabelOccDecl), Right(vm.LabelOrb), Right(vm.LabelExactness)],
                vm.Rows.Select(r => Row(r.Glyph1, r.Glyph2, r.MidpointText, r.OccupantGlyph, r.OccDeclText, r.OrbText, r.ExactnessText))));

    /// <param name="key">Last part of the key for the button that shows this part.</param>
    private AnalysisExportDocument DeclinationsPart(string key, string title, params ExportSection[] sections) =>
        Document("declinations", title, sections, rosetta.GetText(RbFile.RadixDeclinations, $"declinations.btn.{key}"));

    private static FrameworkElement WheelElement(WheelCanvasType type, WheelPlotData data, WheelTheme theme, bool showAspects) => type switch
    {
        WheelCanvasType.House   => new HouseWheelCanvas { PlotData = data, Theme = theme },
        WheelCanvasType.French  => new FrenchWheelCanvas { PlotData = data, Theme = theme, ShowAspects = showAspects },
        WheelCanvasType.Ring    => new RingWheelCanvas { PlotData = data, Theme = theme, ShowAspects = showAspects },
        WheelCanvasType.Dial360 => new Dial360WheelCanvas { PlotData = data, Theme = theme },
        WheelCanvasType.Dial90  => new Dial90WheelCanvas { PlotData = data, Theme = theme },
        WheelCanvasType.Dial45  => new Dial45WheelCanvas { PlotData = data, Theme = theme },
        _                       => new ZodiacWheelCanvas { PlotData = data, Theme = theme, ShowAspects = showAspects }
    };
}
