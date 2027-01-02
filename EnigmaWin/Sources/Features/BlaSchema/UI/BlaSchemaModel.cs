// BlaSchemaModel.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Collections.Generic;
using System.Linq;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Shared.Conversion;
using EnigmaWin.Sources.Features.Shared.Glyphs;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWin.Sources.Features.BlaSchema.UI;

/// <summary>Recomputes a chart with the BLA schema's own fixed point set and house system, then shapes the
/// calculation engine's output into rows ready for grid binding.</summary>
public sealed class BlaSchemaModel
{
    /// <summary>DecanateGlyph is the glyph of the decanate's Chaldean ruler, as in EnigmaApl.</summary>
    public sealed record PositionRow(string FactorGlyph, string FactorName, string PositionText, string SignGlyph, int House, string DecanateGlyph, bool IsEvenRow);

    public sealed record HousePositionRow(int Number, string PositionText, string SignGlyph, string DecanateGlyph, bool IsEvenRow);

    public sealed record CountRow(string Name, int Sign, int House, int Sum, int HCusp, int Total, bool IsEvenRow);

    public sealed record QuadrantRow(string Name, int Count, bool IsEvenRow);

    public sealed record DecanateRow(Factors Ruler, string RulerGlyph, string RulerName, int Count, bool IsEvenRow);

    public sealed record DispositorRow(
        string MainRulerGlyph, string SubRulerGlyph, string RulerPairName,
        string SignSplit, int SignMain, int SignIndirect, int SignSum,
        int HouseMain, int HouseIndirect, int HouseSum,
        int DecanateDirect, int Total, bool IsEvenRow);

    /// <summary>Text contains numbers of signs or houses, Glyphs the matching sign glyphs (empty if there are none), as in EnigmaApl.</summary>
    public sealed record DetailRow(string Name, string Text, string Glyphs, bool IsEvenRow);

    public sealed record CycleRow(string ElemCross, string Description, bool IsEvenRow);

    public sealed record ReinforcementRow(string FactorGlyph, string PositionText, bool IsEvenRow);

    public sealed record PairAnalogRow(string Factor1Glyph, string SignGlyph, string Factor2Glyph, int House, bool IsEvenRow);

    public sealed record ReceptionRow(string Factor1Glyph, string Position1Text, string Factor2Glyph, string Position2Text, bool IsEvenRow);

    public sealed record Result(
        List<PositionRow> Positions,
        List<HousePositionRow> HousePositions,
        List<CountRow> ElementsCounts,
        List<CountRow> CrossesCounts,
        List<QuadrantRow> QuadrantCounts,
        List<DecanateRow> DecanateCounts,
        List<DispositorRow> Dispositors,
        List<DetailRow> Details,
        List<CycleRow> Cycles,
        List<CycleRow> ShortenedCycles,
        List<ReinforcementRow> FactorsInOwnSigns,
        List<ReinforcementRow> FactorsInOwnHouses,
        List<ReinforcementRow> FactorsInOwnMundaneHouses,
        List<ReinforcementRow> HouseLordsInAnalogSigns,
        List<PairAnalogRow> PairsAnalogHouseSign,
        List<ReceptionRow> ReceptionsInSigns,
        List<ReceptionRow> ReceptionsInHouses,
        List<ReceptionRow> ReceptionsInMundaneHouses);

    public Result Calculate(
        NamedChart namedChart,
        IRosetta rosetta,
        HouseSystems houseSystem,
        BlaApogeeCorrectionType correctionType,
        bool useTrueNode,
        bool useChiron,
        bool useCeres,
        bool useDecanates)
    {
        var northNode = Factors.NorthNode;
        var southNode = Factors.SouthNode;

        var requestedFactors = BlaSchemaDomain.BuildRequestedFactors(useChiron, useCeres, correctionType);
        // As in EnigmaApl: always calculate with the default configuration (tropical, geocentric, lots with sect),
        // never with the user's active configuration, so the BLA schema does not depend on e.g. a sidereal zodiac.
        var calcConfig = CalculationConfig.Default with
        {
            HouseSystem = houseSystem,
            // The schema's own node choice (mean/true); mean is the default, as in EnigmaApl.
            LunarNodeType = useTrueNode ? LunarNodeTypes.TrueNode : LunarNodeTypes.MeanNode
        };

        var calcRequest = new CalcRequest(
            julianDay: namedChart.Chart.JulianDay,
            factorsToUse: requestedFactors,
            houseSystem: houseSystem.SeId(),
            seFlags: 258,
            latitude: namedChart.Latitude,
            longitude: namedChart.Longitude,
            height: namedChart.Height,
            configData: calcConfig);

        var chart = AstronCalcOrchestrator.PerformCalculation(calcRequest);

        var points = new Dictionary<Factors, double>();
        foreach (var factor in requestedFactors)
        {
            if (chart.Coordinates.TryGetValue(factor, out var pos) && pos.Ecliptical.Length > 0)
            {
                points[factor] = pos.Ecliptical[0].MainPos;
            }
        }
        points[Factors.Ascendant] = chart.HousePositions.Ascendant.Longitude;
        points[Factors.Mc] = chart.HousePositions.Midheaven.Longitude;

        var cusps = new Dictionary<int, double>();
        for (var i = 0; i < chart.HousePositions.Cusps.Length; i++)
        {
            cusps[i + 1] = chart.HousePositions.Cusps[i].Longitude;
        }

        var chartLongitudes = new BlaChartLongitudes(points, cusps);
        var orchestrator = new BlaSchemaOrchestrator(chartLongitudes, useDecanates, northNode, southNode, correctionType);

        var signCounts = orchestrator.GetSignCounts();
        var houseCounts = orchestrator.GetHouseCounts();
        var planetsInHouses = orchestrator.GetPlanetsInHouses();
        var signsOnCusps = orchestrator.GetSignsOnCusps();
        var (crosses, elements) = orchestrator.GetCrossElementCounts();

        return new Result(
            Positions: BuildPositionRows(orchestrator.GetPointDetails(), rosetta),
            HousePositions: BuildHousePositionRows(orchestrator.GetHouseDetails()),
            ElementsCounts: BuildCountRows(elements, ["fire", "earth", "air", "water"], rosetta),
            CrossesCounts: BuildCountRows(crosses, ["cardinal", "fixed", "mutable"], rosetta),
            QuadrantCounts: BuildQuadrantRows(orchestrator.GetQuadrantCounts(), rosetta),
            DecanateCounts: BuildDecanateRows(orchestrator.GetDecanateCounts(), rosetta),
            Dispositors: BuildDispositorRows(orchestrator.GetDispositors(useDecanates), rosetta),
            Details: BuildDetailRows(orchestrator.GetDetails(), rosetta),
            Cycles: BuildCycleRows(orchestrator.GetCycles(), rosetta, CycleDescription),
            ShortenedCycles: BuildCycleRows(orchestrator.GetShortenedCycles(), rosetta, ShortenedCycleDescription),
            FactorsInOwnSigns: BuildReinforcementRows(orchestrator.GetPointsInOwnSign(), isHouse: false, correctionType),
            FactorsInOwnHouses: BuildReinforcementRows(orchestrator.GetPointsInOwnHouse(), isHouse: true, correctionType),
            FactorsInOwnMundaneHouses: BuildReinforcementRows(orchestrator.GetPointsInOwnMundaneHouse(), isHouse: true, correctionType),
            HouseLordsInAnalogSigns: BuildReinforcementRows(orchestrator.GetRulersInHouseAsSign(), isHouse: false, correctionType),
            PairsAnalogHouseSign: BuildPairAnalogRows(orchestrator.GetFactorPairsAnalogHouseSigns()),
            ReceptionsInSigns: BuildReceptionRows(orchestrator.GetReceptionsInSigns(), isHouse: false),
            ReceptionsInHouses: BuildReceptionRows(orchestrator.GetReceptionsInHouses(), isHouse: true),
            ReceptionsInMundaneHouses: BuildReceptionRows(orchestrator.GetReceptionsInMundaneHouses(), isHouse: true));
    }

    private static string FactorName(Factors factor, IRosetta rosetta) => rosetta.GetText(RbFile.Localizable, factor.LocalizedName());

    private static string SignGlyph(int signIndex) => GlyphSelector.GetGlyphForSign((Signs)signIndex);

    /// <summary>Glyph of the Chaldean ruler of a decanate (1..7), as shown in EnigmaApl.</summary>
    private static string DecanateGlyph(int decanate)
    {
        var ruler = BlaSchemaDomain.DecanateRulers().Find(r => r.Decan == decanate);
        return ruler is null ? " " : GlyphSelector.GetGlyphForFactor(ruler.Ruler);
    }

    private static string PositionText(double longitude) => PositionInDegreesConversion.DoubleToDms(longitude % 30.0);

    private static List<PositionRow> BuildPositionRows(List<BlaPointDetails> details, IRosetta rosetta)
    {
        var rows = new List<PositionRow>();
        var i = 0;
        foreach (var detail in details)
        {
            rows.Add(new PositionRow(
                GlyphSelector.GetGlyphForFactor(detail.Point),
                FactorName(detail.Point, rosetta),
                PositionText(detail.Longitude),
                SignGlyph(detail.Sign),
                detail.House,
                DecanateGlyph(detail.Decanate),
                i++ % 2 == 0));
        }
        return rows;
    }

    private static List<HousePositionRow> BuildHousePositionRows(List<BlaHouseDetails> details)
    {
        var rows = new List<HousePositionRow>();
        var i = 0;
        foreach (var detail in details)
        {
            rows.Add(new HousePositionRow(
                detail.HouseNr,
                PositionText(detail.Longitude),
                SignGlyph(detail.SignOnCusp),
                DecanateGlyph(detail.Decanate),
                i++ % 2 == 0));
        }
        return rows;
    }

    private static List<CountRow> BuildCountRows(Dictionary<int, BlaSignHouseCountLine> counts, string[] labelKeys, IRosetta rosetta)
    {
        var rows = new List<CountRow>();
        var i = 0;
        foreach (var key in labelKeys)
        {
            var index = i + 1;
            if (!counts.TryGetValue(index, out var line)) { i++; continue; }
            rows.Add(new CountRow(
                rosetta.GetText(RbFile.RadixBlaSchema, $"blaschema.label.{key}"),
                line.Sign, line.House, line.Sum, line.HCusp, line.Total,
                i % 2 == 0));
            i++;
        }
        return rows;
    }

    private static List<QuadrantRow> BuildQuadrantRows(Dictionary<int, int> quadrantCounts, IRosetta rosetta)
    {
        var rows = new List<QuadrantRow>();
        for (var q = 1; q <= 4; q++)
        {
            rows.Add(new QuadrantRow(
                rosetta.GetText(RbFile.RadixBlaSchema, $"blaschema.label.quadrant{q}"),
                quadrantCounts.GetValueOrDefault(q, 0),
                (q - 1) % 2 == 0));
        }
        return rows;
    }

    private static List<DecanateRow> BuildDecanateRows(Dictionary<Factors, int> counts, IRosetta rosetta)
    {
        var rows = new List<DecanateRow>();
        var i = 0;
        foreach (var decanateRuler in BlaSchemaDomain.DecanateRulers())
        {
            rows.Add(new DecanateRow(
                decanateRuler.Ruler,
                GlyphSelector.GetGlyphForFactor(decanateRuler.Ruler),
                FactorName(decanateRuler.Ruler, rosetta),
                counts.GetValueOrDefault(decanateRuler.Ruler, 0),
                i++ % 2 == 0));
        }
        return rows;
    }

    private static List<DispositorRow> BuildDispositorRows(List<BlaDispositorLine> lines, IRosetta rosetta)
    {
        var rows = new List<DispositorRow>();
        var i = 0;
        foreach (var line in lines)
        {
            rows.Add(new DispositorRow(
                GlyphSelector.GetGlyphForFactor(line.MainRuler),
                GlyphSelector.GetGlyphForFactor(line.SubRuler),
                $"{FactorName(line.MainRuler, rosetta)}/{FactorName(line.SubRuler, rosetta)}",
                $"{line.MainRulerSignCount}/{line.SubRulerSignCount}",
                line.SumRulerSignCount,
                line.IndirectRulerSignCount,
                line.TotalRulerSignCount,
                line.DirectRulerHouseCount,
                line.IndirectRulerHouseCount,
                line.SumRulerHouseCount,
                line.DirectRulerDecanateCount,
                line.Total,
                i++ % 2 == 0));
        }
        return rows;
    }

    private static List<DetailRow> BuildDetailRows(BlaDetailsData details, IRosetta rosetta)
    {
        string T(string key) => rosetta.GetText(RbFile.RadixBlaSchema, key);
        var rows = new List<DetailRow>
        {
            new(T("blaschema.details.sistersignasc"), details.SisterSignAsc.ToString(), SignGlyph(details.SisterSignAsc), true),
            new(T("blaschema.details.clampedhouses"), string.Join(" - ", details.ClampedHouses), "", false),
            new(T("blaschema.details.interceptedsigns"), string.Join(" - ", details.InterceptedSigns),
                string.Join(" ", details.InterceptedSigns.ConvertAll(s => SignGlyph(s))), true),
            new(T("blaschema.details.groundnote"), string.Join(" - ", details.GroundNote), "", false),
            new(T("blaschema.details.lordascinhouses"), string.Join(" - ", details.LordAscInHouses), "", true),
            new(T("blaschema.details.mooninhouse"), details.MoonInHouse.ToString(), "", false)
        };
        return rows;
    }

    private static List<CycleRow> BuildCycleRows(BlaCyclesData cycles, IRosetta rosetta, System.Func<List<(int, int)>, string> describe)
    {
        string T(string key) => rosetta.GetText(RbFile.RadixBlaSchema, key);
        var groups = new (string Key, List<(int, int)> Items)[]
        {
            ("cardinal", cycles.Cardinal), ("fixed", cycles.Fixed), ("mutable", cycles.Mutable),
            ("fire", cycles.Fire), ("earth", cycles.Earth), ("air", cycles.Air), ("water", cycles.Water)
        };

        var rows = new List<CycleRow>();
        var i = 0;
        foreach (var (key, items) in groups)
        {
            var description = items.Count == 0 ? "—" : describe(items);
            rows.Add(new CycleRow(T($"blaschema.label.{key}"), description, i++ % 2 == 0));
        }
        return rows;
    }

    /// <summary>Cycle description as in EnigmaApl: "a>>b"; a pair that occurs more than once is shown once, with an asterisk.</summary>
    private static string CycleDescription(List<(int, int)> cycles)
    {
        var doubleValues = new List<(int, int)>();
        for (var i = 0; i < cycles.Count; i++)
        {
            for (var j = i + 1; j < cycles.Count; j++)
            {
                if (cycles[i] == cycles[j]) doubleValues.Add(cycles[i]);
            }
        }

        var handled = new List<(int, int)>();
        var parts = new List<string>();
        foreach (var cycle in cycles)
        {
            var asterisk = "";
            if (doubleValues.Contains(cycle))
            {
                if (handled.Contains(cycle)) continue;
                asterisk = "*";
                handled.Add(cycle);
            }
            parts.Add($"{cycle.Item1}>>{cycle.Item2}{asterisk}");
        }
        return string.Join(", ", parts);
    }

    /// <summary>Shortened cycle description as in EnigmaApl: "L.a = L.b".</summary>
    private static string ShortenedCycleDescription(List<(int, int)> cycles) =>
        string.Join(", ", cycles.ConvertAll(c => $"L.{c.Item1} = L.{c.Item2}"));

    private static List<ReinforcementRow> BuildReinforcementRows(Dictionary<Factors, int> factors, bool isHouse,
        BlaApogeeCorrectionType correctionType)
    {
        var rows = new List<ReinforcementRow>();
        var i = 0;
        foreach (var factor in BlaSchemaDomain.OrderPoints(factors.Keys, correctionType))
        {
            var value = factors[factor];
            rows.Add(new ReinforcementRow(
                GlyphSelector.GetGlyphForFactor(factor),
                isHouse ? value.ToString() : SignGlyph(value),
                i++ % 2 == 0));
        }
        return rows;
    }

    private static List<PairAnalogRow> BuildPairAnalogRows(List<FactorPairAnalogHouseSign> pairs)
    {
        var rows = new List<PairAnalogRow>();
        var i = 0;
        foreach (var pair in pairs)
        {
            rows.Add(new PairAnalogRow(
                GlyphSelector.GetGlyphForFactor(pair.PointInSign),
                SignGlyph(pair.Sign),
                GlyphSelector.GetGlyphForFactor(pair.PointInHouse),
                pair.House,
                i++ % 2 == 0));
        }
        return rows;
    }

    private static List<ReceptionRow> BuildReceptionRows(List<Reception> receptions, bool isHouse)
    {
        var rows = new List<ReceptionRow>();
        var i = 0;
        foreach (var reception in receptions)
        {
            rows.Add(new ReceptionRow(
                GlyphSelector.GetGlyphForFactor(reception.Point1),
                isHouse ? reception.SignOrHouse1.ToString() : SignGlyph(reception.SignOrHouse1),
                GlyphSelector.GetGlyphForFactor(reception.Point2),
                isHouse ? reception.SignOrHouse2.ToString() : SignGlyph(reception.SignOrHouse2),
                i++ % 2 == 0));
        }
        return rows;
    }
}
