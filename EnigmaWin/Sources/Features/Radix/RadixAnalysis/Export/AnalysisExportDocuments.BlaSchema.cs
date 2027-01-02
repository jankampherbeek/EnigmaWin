// AnalysisExportDocuments.BlaSchema.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Collections.Generic;
using System.Linq;
using EnigmaWin.Sources.Features.BlaSchema.UI;
using EnigmaWin.Sources.Features.Shared.UI;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.Export;

public sealed partial class AnalysisExportDocuments
{
    /// <summary>The visible section of the schema.</summary>
    public AnalysisExportDocument BlaSchema(BlaSchemaViewModel vm)
    {
        var (part, sections) = vm switch
        {
            { ShowCounts: true }         => (vm.LabelSectionCounts, BlaCounts(vm)),
            { ShowDispositors: true }    => (vm.LabelSectionDispositors, BlaDispositors(vm)),
            { ShowDetailsCycles: true }  => (vm.LabelSectionDetailsCycles, BlaDetailsCycles(vm)),
            { ShowReinforcements: true } => (vm.LabelSectionReinforcements, BlaReinforcements(vm)),
            { ShowReceptions: true }     => (vm.LabelSectionReceptions, BlaReceptions(vm)),
            _                            => (vm.LabelSectionConfigPositions, BlaPositions(vm))
        };
        var settings = Settings(
            vm.UseChiron ? vm.LabelUseChiron : "",
            vm.UseCeres ? vm.LabelUseCeres : "",
            vm.UseDecanates ? vm.LabelUseDecanates : "",
            vm.UseTrueNode ? vm.LabelUseTrueNode : "",
            $"{vm.LabelCorrectionType.TrimEnd(':', ' ')}: {vm.CorrectionTypeNames[vm.CorrectionTypeIndex]}");
        return Document("blaschema", $"{vm.LabelTitle} - {part}", sections, part, [settings],
            ChartCaption.FromSession(vm.HouseSystem, ChartConfigBasis.TropicalGeocentric));
    }

    private static List<ExportSection> BlaPositions(BlaSchemaViewModel vm) =>
    [
        Table(vm.LabelPositionsTitle,
            [NoHeader, new(vm.LabelColFactor), new(vm.LabelColPosition), Right(vm.LabelColHouse), Center(vm.LabelColDecanate)],
            vm.Positions.Select(r => Row(r.FactorGlyph, r.FactorName, Position(r.PositionText, r.SignGlyph), $"{r.House}", r.DecanateGlyph))),
        Table(vm.LabelHousePositionsTitle,
            [Right(vm.LabelColCusp), new(vm.LabelColPosition), Center(vm.LabelColDecanate)],
            vm.HousePositions.Select(r => Row($"{r.Number}", Position(r.PositionText, r.SignGlyph), r.DecanateGlyph)))
    ];

    private static List<ExportSection> BlaCounts(BlaSchemaViewModel vm)
    {
        ExportTable Counts(string title, IEnumerable<BlaSchemaModel.CountRow> rows) => Table(title,
            [NoHeader, Right(vm.LabelColSign), Right(vm.LabelColHouse), Right(vm.LabelColSum), Right(vm.LabelColHCusp), Right(vm.LabelColTotal)],
            rows.Select(r => Row(r.Name, $"{r.Sign}", $"{r.House}", $"{r.Sum}", $"{r.HCusp}", $"{r.Total}")));

        ExportFigure Chart(IEnumerable<(string, double)> values)
        {
            var list = values.ToList();
            return new ExportFigure("", () => new DonutChart(list));
        }

        List<ExportSection> sections =
        [
            Counts(vm.LabelElementsTitle, vm.ElementsCounts),
            Chart(vm.ElementsCounts.Select(r => (r.Name, (double)r.Total))),
            Counts(vm.LabelCrossesTitle, vm.CrossesCounts),
            Chart(vm.CrossesCounts.Select(r => (r.Name, (double)r.Total))),
            Table(vm.LabelQuadrantsTitle, [NoHeader, Right(vm.LabelColCount)], vm.QuadrantCounts.Select(r => Row(r.Name, $"{r.Count}"))),
            Chart(vm.QuadrantCounts.Select(r => (r.Name, (double)r.Count)))
        ];
        if (!vm.UseDecanates) return sections;

        var decanates = vm.DecanateCounts.Select(r => (r.RulerName, (double)r.Count, BlaCountsSection.DecanateRulerColor(r.Ruler))).ToList();
        sections.Add(Table(vm.LabelDecanatesTitle, [NoHeader, NoHeader, Right(vm.LabelColCount)],
            vm.DecanateCounts.Select(r => Row(r.RulerGlyph, r.RulerName, $"{r.Count}"))));
        sections.Add(new ExportFigure("", () => new DonutChart(decanates)));
        return sections;
    }

    private static List<ExportSection> BlaDispositors(BlaSchemaViewModel vm)
    {
        var totals = vm.Dispositors.Select(r => (r.RulerPairName, (double)r.Total)).ToList();
        return
        [
            Table(vm.LabelDispositorsTitle,
                [new(vm.LabelColRulers), Right(vm.LabelColSplit), Right(vm.LabelColMain), Right(vm.LabelColIndirect), Right(vm.LabelColSum),
                 Right(vm.LabelColHouse), Right(vm.LabelColIndirect), Right(vm.LabelColSum), Right(vm.LabelColDecanateShort), Right(vm.LabelColTotal)],
                vm.Dispositors.Select(r => Row(
                    $"{r.MainRulerGlyph} {r.SubRulerGlyph}", r.SignSplit, $"{r.SignMain}", $"{r.SignIndirect}", $"{r.SignSum}",
                    $"{r.HouseMain}", $"{r.HouseIndirect}", $"{r.HouseSum}", $"{r.DecanateDirect}", $"{r.Total}"))),
            new ExportFigure("", () => new DonutChart(totals))
        ];
    }

    private static List<ExportSection> BlaDetailsCycles(BlaSchemaViewModel vm)
    {
        static ExportTable Cycles(string title, IEnumerable<BlaSchemaModel.CycleRow> rows) =>
            Table(title, [NoHeader, NoHeader], rows.Select(r => Row(r.ElemCross, r.Description)));

        return
        [
            Table(vm.LabelDetailsTitle, [NoHeader, NoHeader, NoHeader], vm.Details.Select(r => Row(r.Name, r.Text, r.Glyphs))),
            Cycles(vm.LabelCyclesTitle, vm.Cycles),
            Cycles(vm.LabelShortenedCyclesTitle, vm.ShortenedCycles)
        ];
    }

    private static List<ExportSection> BlaReinforcements(BlaSchemaViewModel vm)
    {
        ExportTable Reinforcements(string title, IEnumerable<BlaSchemaModel.ReinforcementRow> rows) =>
            Table(title, [NoHeader, NoHeader, NoHeader], rows.Select(r => Row(r.FactorGlyph, vm.LabelConnectorIn, r.PositionText)));

        return
        [
            Reinforcements(vm.LabelInOwnSignTitle, vm.FactorsInOwnSigns),
            Reinforcements(vm.LabelInOwnHouseTitle, vm.FactorsInOwnHouses),
            Reinforcements(vm.LabelInOwnMundaneHouseTitle, vm.FactorsInOwnMundaneHouses),
            Reinforcements(vm.LabelLordInAnalogSignTitle, vm.HouseLordsInAnalogSigns),
            Table(vm.LabelPairsAnalogTitle, [NoHeader],
                vm.PairsAnalogHouseSign.Select(r => Row($"{r.Factor1Glyph} + {r.Factor2Glyph} = {r.House} + {r.SignGlyph}")))
        ];
    }

    private static List<ExportSection> BlaReceptions(BlaSchemaViewModel vm)
    {
        static ExportTable Receptions(string title, IEnumerable<BlaSchemaModel.ReceptionRow> rows) => Table(title, [NoHeader],
            rows.Select(r => Row($"{r.Factor1Glyph} + {r.Factor2Glyph} = {r.Position1Text} + {r.Position2Text}")));

        return
        [
            Receptions(vm.LabelReceptionsInSignsTitle, vm.ReceptionsInSigns),
            Receptions(vm.LabelReceptionsInHousesTitle, vm.ReceptionsInHouses),
            Receptions(vm.LabelReceptionsInMundaneHousesTitle, vm.ReceptionsInMundaneHouses)
        ];
    }
}
