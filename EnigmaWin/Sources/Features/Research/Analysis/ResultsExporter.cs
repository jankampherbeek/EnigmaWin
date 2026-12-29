// ResultsExporter.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWin.Sources.Features.Shared.Conversion;

namespace EnigmaWin.Sources.Features.Research.Analysis;

// ── Errors ────────────────────────────────────────────────────────────────────

public enum ResultsExporterError { WriteFailed, UnsupportedResult }

public sealed class ResultsExporterException(ResultsExporterError error, string detail = "")
    : Exception($"ResultsExporter error: {error} {detail}") { public ResultsExporterError Error => error; }

// ── Exporter ──────────────────────────────────────────────────────────────────

/// <summary>Exports analysis results to a semicolon-delimited CSV file.
/// Each AnalysisResult case produces its own column layout.
/// The first line always states the type of inquiry.
/// When divisor > 1, control-group counts are divided by divisor and formatted to one decimal place.
/// All texts (headers, factor and sign names) are localized in the language of the user interface.</summary>
public sealed class ResultsExporter(IRosetta rosetta)
{
    /// <summary>Exports result to a CSV file at destinationPath.</summary>
    /// <param name="result">The analysis result to export.</param>
    /// <param name="destinationPath">Full path of the output file.</param>
    /// <param name="divisor">1 for raw control counts; cgMultiplication for proportional counts.</param>
    public void Export(AnalysisResult result, string destinationPath, int divisor = 1)
    {
        var csv = result switch
        {
            AnalysisResult.FactorsInSigns  r => BuildFactorsInSignsCsv(r.Result,  divisor),
            AnalysisResult.FactorsInHouses r => BuildFactorsInHousesCsv(r.Result, divisor),
            AnalysisResult.Aspects         r => BuildAspectsCsv(r.Result,         divisor),
            AnalysisResult.Unaspect        r => BuildUnaspectCsv(r.Result,        divisor),
            AnalysisResult.Midpoints       r => BuildMidpointsCsv(r.Result,       divisor),
            AnalysisResult.Harmonics       r => BuildHarmonicsCsv(r.Result,       divisor),
            AnalysisResult.Parallels       r => BuildParallelsCsv(r.Result,       divisor),
            AnalysisResult.DeclMidpoints   r => BuildDeclMidpointsCsv(r.Result,   divisor),
            AnalysisResult.Oob             r => BuildOobCsv(r.Result,             divisor),
            _ => throw new ResultsExporterException(ResultsExporterError.UnsupportedResult)
        };
        var output = $"{InquiryLine(result)}\n\n{csv}";
        try { File.WriteAllText(destinationPath, output, Encoding.UTF8); }
        catch { throw new ResultsExporterException(ResultsExporterError.WriteFailed, destinationPath); }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>First line of every export: the localized type of inquiry.</summary>
    private string InquiryLine(AnalysisResult result)
    {
        var inquiryKey = result switch
        {
            AnalysisResult.FactorsInSigns  => "enum.inquiry.factorsinsigns",
            AnalysisResult.FactorsInHouses => "enum.inquiry.factorsinhouses",
            AnalysisResult.Aspects         => "enum.inquiry.aspects",
            AnalysisResult.Unaspect        => "enum.inquiry.unaspect",
            AnalysisResult.Midpoints       => "enum.inquiry.midpoints",
            AnalysisResult.Harmonics       => "enum.inquiry.harmonics",
            AnalysisResult.Parallels       => "enum.inquiry.parallels",
            AnalysisResult.DeclMidpoints   => "enum.inquiry.declmidpoints",
            AnalysisResult.Oob             => "enum.inquiry.oob",
            _ => throw new ResultsExporterException(ResultsExporterError.UnsupportedResult)
        };
        return $"{T("inquiry")};{rosetta.GetText(RbFile.Localizable, inquiryKey)}";
    }

    private const string CsvKeyPrefix = "view.researchresultscreen.csv.";

    /// <summary>Localized text for a CSV export key (without the common prefix).</summary>
    private string T(string key) => rosetta.GetText(RbFile.ResearchProjects, CsvKeyPrefix + key);

    /// <summary>Localized display name of a factor.</summary>
    private string Name(Factors factor) => rosetta.GetText(RbFile.Localizable, factor.LocalizedName());

    /// <summary>Localized display name of a sign.</summary>
    private string Name(Signs sign) => rosetta.GetText(RbFile.Localizable, sign.LocalizedName());

    private string LblData    => T("data");
    private string LblControl => T("control");
    private string LblTotal   => T("total");

    /// <summary>Comment line with the number of skipped records.</summary>
    private string SkippedLine(int count) => $"# {T("skipped")}: {count}";

    private static string Ctrl(int count, int divisor) =>
        divisor > 1 ? DecimalFormat.Fixed((double)count / divisor, 1)
                    : count.ToString();

    // ── Factors in Signs ──────────────────────────────────────────────────────

    private string BuildFactorsInSignsCsv(FactorsInSignsResult result, int divisor)
    {
        var lines = new List<string>();
        var signHeaders = string.Join(";", Enum.GetValues<Signs>().Select(Name));
        var colHeader   = $"{T("factor")};{signHeaders};{LblTotal}";

        var dataSignTotals = Enumerable.Range(0, 12)
            .Select(si => result.Distributions.Sum(d => d.SignCounts[si].DataCount)).ToList();
        var ctrlSignTotals = Enumerable.Range(0, 12)
            .Select(si => result.Distributions.Sum(d => d.SignCounts[si].ControlCount)).ToList();
        var dataGrandTotal = dataSignTotals.Sum();
        var ctrlGrandTotal = ctrlSignTotals.Sum();

        lines.Add(LblData);
        lines.Add(colHeader);
        foreach (var dist in result.Distributions)
        {
            var dataCells = string.Join(";", dist.SignCounts.Select(c => c.DataCount));
            lines.Add($"{Name(dist.Factor)};{dataCells};{dist.TotalData}");
        }
        lines.Add($"{LblTotal};{string.Join(";", dataSignTotals)};{dataGrandTotal}");

        lines.Add("");
        lines.Add(LblControl);
        lines.Add(colHeader);
        foreach (var dist in result.Distributions)
        {
            var ctrlCells = string.Join(";", dist.SignCounts.Select(c => Ctrl(c.ControlCount, divisor)));
            lines.Add($"{Name(dist.Factor)};{ctrlCells};{Ctrl(dist.TotalControl, divisor)}");
        }
        lines.Add($"{LblTotal};{string.Join(";", ctrlSignTotals.Select(t => Ctrl(t, divisor)))};{Ctrl(ctrlGrandTotal, divisor)}");

        if (result.SkippedRecords > 0) { lines.Add(""); lines.Add(SkippedLine(result.SkippedRecords)); }
        return string.Join("\n", lines);
    }

    // ── Factors in Houses ─────────────────────────────────────────────────────

    private string BuildFactorsInHousesCsv(FactorsInHousesResult result, int divisor)
    {
        var lines = new List<string>();
        var houseHeaders = string.Join(";", Enumerable.Range(1, result.NrOfHouses).Select(h => string.Format(T("house"), h)));
        var colHeader    = $"{T("factor")};{houseHeaders};{LblTotal}";

        var dataHouseTotals = Enumerable.Range(0, result.NrOfHouses)
            .Select(hi => result.Distributions.Sum(d => d.HouseCounts[hi].DataCount)).ToList();
        var ctrlHouseTotals = Enumerable.Range(0, result.NrOfHouses)
            .Select(hi => result.Distributions.Sum(d => d.HouseCounts[hi].ControlCount)).ToList();
        var dataGrandTotal = dataHouseTotals.Sum();
        var ctrlGrandTotal = ctrlHouseTotals.Sum();

        lines.Add(LblData);
        lines.Add(colHeader);
        foreach (var dist in result.Distributions)
        {
            var dataCells = string.Join(";", dist.HouseCounts.Select(c => c.DataCount));
            lines.Add($"{Name(dist.Factor)};{dataCells};{dist.TotalData}");
        }
        lines.Add($"{LblTotal};{string.Join(";", dataHouseTotals)};{dataGrandTotal}");

        lines.Add("");
        lines.Add(LblControl);
        lines.Add(colHeader);
        foreach (var dist in result.Distributions)
        {
            var ctrlCells = string.Join(";", dist.HouseCounts.Select(c => Ctrl(c.ControlCount, divisor)));
            lines.Add($"{Name(dist.Factor)};{ctrlCells};{Ctrl(dist.TotalControl, divisor)}");
        }
        lines.Add($"{LblTotal};{string.Join(";", ctrlHouseTotals.Select(t => Ctrl(t, divisor)))};{Ctrl(ctrlGrandTotal, divisor)}");

        if (result.SkippedRecords > 0) { lines.Add(""); lines.Add(SkippedLine(result.SkippedRecords)); }
        return string.Join("\n", lines);
    }

    // ── Aspects ───────────────────────────────────────────────────────────────

    private string BuildAspectsCsv(AspectsResult result, int divisor)
    {
        var lines  = new List<string>();
        var angles = result.Counts.Select(c => c.AspectAngle).Distinct().OrderBy(a => a).ToList();

        var seenPairs  = new HashSet<string>();
        var factorPairs = new List<(Factors, Factors)>();
        foreach (var c in result.Counts)
        {
            var key = $"{(int)c.Factor1}-{(int)c.Factor2}";
            if (seenPairs.Add(key)) factorPairs.Add((c.Factor1, c.Factor2));
        }

        int Lookup(Factors f1, Factors f2, double angle, bool isData)
        {
            var match = result.Counts.FirstOrDefault(c => c.Factor1 == f1 && c.Factor2 == f2 && c.AspectAngle == angle);
            return match is null ? 0 : (isData ? match.DataCount : match.ControlCount);
        }

        var angleHeaders = string.Join(";", angles.Select(a => FormatAngle(a) + "°"));
        var colHeader    = $"{T("factor1")};{T("factor2")};{angleHeaders};{LblTotal}";

        foreach (var (sectionLabel, isData) in new[] { (LblData, true), (LblControl, false) })
        {
            var angleTotals = angles.Select(angle =>
                result.Counts.Where(c => c.AspectAngle == angle)
                             .Sum(c => isData ? c.DataCount : c.ControlCount)).ToList();
            var grandTotal = angleTotals.Sum();

            lines.Add(sectionLabel);
            lines.Add(colHeader);
            foreach (var (f1, f2) in factorPairs)
            {
                var row      = angles.Select(a => Lookup(f1, f2, a, isData)).ToList();
                var rowTotal = row.Sum();
                var cells    = string.Join(";", row.Select(v => isData ? v.ToString() : Ctrl(v, divisor)));
                var rowTotalStr = isData ? rowTotal.ToString() : Ctrl(rowTotal, divisor);
                lines.Add($"{Name(f1)};{Name(f2)};{cells};{rowTotalStr}");
            }
            var totCells    = string.Join(";", angleTotals.Select(t => isData ? t.ToString() : Ctrl(t, divisor)));
            var grandTotalStr = isData ? grandTotal.ToString() : Ctrl(grandTotal, divisor);
            lines.Add($"{LblTotal};;{totCells};{grandTotalStr}");
            lines.Add("");
        }

        if (result.SkippedRecords > 0) lines.Add(SkippedLine(result.SkippedRecords));
        return string.Join("\n", lines);
    }

    // ── Unaspect ──────────────────────────────────────────────────────────────

    private string BuildUnaspectCsv(UnaspectResult result, int divisor)
    {
        var lines     = new List<string>();
        var colHeader = $"{T("factor")};{T("count")}";

        lines.Add(LblData);
        lines.Add(colHeader);
        foreach (var c in result.Counts) lines.Add($"{Name(c.Factor)};{c.DataCount}");
        lines.Add($"{LblTotal};{result.Counts.Sum(c => c.DataCount)}");

        lines.Add("");
        lines.Add(LblControl);
        lines.Add(colHeader);
        foreach (var c in result.Counts) lines.Add($"{Name(c.Factor)};{Ctrl(c.ControlCount, divisor)}");
        lines.Add($"{LblTotal};{Ctrl(result.Counts.Sum(c => c.ControlCount), divisor)}");

        if (result.SkippedRecords > 0) { lines.Add(""); lines.Add(SkippedLine(result.SkippedRecords)); }
        return string.Join("\n", lines);
    }

    // ── Midpoints ─────────────────────────────────────────────────────────────

    private string BuildMidpointsCsv(MidpointsResult result, int divisor)
    {
        var lines     = new List<string>();
        var colHeader = $"{T("factora")};{T("factorb")};{T("occupant")};{T("dialsize")};{T("count")}";

        lines.Add(LblData);
        lines.Add(colHeader);
        foreach (var c in result.Counts)
            lines.Add($"{Name(c.FactorA)};{Name(c.FactorB)};{Name(c.Occupant)};{c.DialSize};{c.DataCount}");
        lines.Add($"{LblTotal};;;;{result.Counts.Sum(c => c.DataCount)}");

        lines.Add("");
        lines.Add(LblControl);
        lines.Add(colHeader);
        foreach (var c in result.Counts)
            lines.Add($"{Name(c.FactorA)};{Name(c.FactorB)};{Name(c.Occupant)};{c.DialSize};{Ctrl(c.ControlCount, divisor)}");
        lines.Add($"{LblTotal};;;;{Ctrl(result.Counts.Sum(c => c.ControlCount), divisor)}");

        if (result.SkippedRecords > 0) { lines.Add(""); lines.Add(SkippedLine(result.SkippedRecords)); }
        return string.Join("\n", lines);
    }

    // ── Harmonics ─────────────────────────────────────────────────────────────

    private string BuildHarmonicsCsv(HarmonicsResult result, int divisor)
    {
        var lines     = new List<string>();
        var colHeader = $"{T("harmonicfactor")};{T("radixfactor")};{T("count")}";

        lines.Add($"{T("harmonicnumber")};{result.HarmonicNumber}");
        lines.Add("");

        lines.Add(LblData);
        lines.Add(colHeader);
        foreach (var c in result.Counts) lines.Add($"{Name(c.HarmonicFactor)};{Name(c.RadixFactor)};{c.DataCount}");
        lines.Add($"{LblTotal};;{result.Counts.Sum(c => c.DataCount)}");

        lines.Add("");
        lines.Add(LblControl);
        lines.Add(colHeader);
        foreach (var c in result.Counts) lines.Add($"{Name(c.HarmonicFactor)};{Name(c.RadixFactor)};{Ctrl(c.ControlCount, divisor)}");
        lines.Add($"{LblTotal};;{Ctrl(result.Counts.Sum(c => c.ControlCount), divisor)}");

        if (result.SkippedRecords > 0) { lines.Add(""); lines.Add(SkippedLine(result.SkippedRecords)); }
        return string.Join("\n", lines);
    }

    // ── Parallels ─────────────────────────────────────────────────────────────

    private string BuildParallelsCsv(ParallelsResult result, int divisor)
    {
        var lines     = new List<string>();
        var colHeader = $"{T("factor1")};{T("factor2")};{T("parallel")};{T("contraparallel")};{LblTotal}";

        var seen  = new HashSet<string>();
        var pairs = new List<(Factors, Factors)>();
        foreach (var c in result.Counts)
        {
            var key = $"{(int)c.Factor1}-{(int)c.Factor2}";
            if (seen.Add(key)) pairs.Add((c.Factor1, c.Factor2));
        }
        pairs.Sort((x, y) =>
        {
            var cmp = x.Item1.StandardIndex().CompareTo(y.Item1.StandardIndex());
            return cmp != 0 ? cmp : x.Item2.StandardIndex().CompareTo(y.Item2.StandardIndex());
        });

        (int data, int control) ParallelCount(Factors f1, Factors f2, bool isContra)
        {
            var match = result.Counts.FirstOrDefault(c => c.Factor1 == f1 && c.Factor2 == f2 && c.IsContraParallel == isContra);
            return (match?.DataCount ?? 0, match?.ControlCount ?? 0);
        }

        foreach (var (sectionLabel, isData) in new[] { (LblData, true), (LblControl, false) })
        {
            lines.Add(sectionLabel);
            lines.Add(colHeader);
            var totalP = 0; var totalC = 0;
            foreach (var (f1, f2) in pairs)
            {
                var p    = ParallelCount(f1, f2, isContra: false);
                var c    = ParallelCount(f1, f2, isContra: true);
                var pRaw = isData ? p.data    : p.control;
                var cRaw = isData ? c.data    : c.control;
                var pOut = isData ? pRaw.ToString() : Ctrl(pRaw, divisor);
                var cOut = isData ? cRaw.ToString() : Ctrl(cRaw, divisor);
                var sOut = isData ? (pRaw + cRaw).ToString() : Ctrl(pRaw + cRaw, divisor);
                lines.Add($"{Name(f1)};{Name(f2)};{pOut};{cOut};{sOut}");
                totalP += pRaw; totalC += cRaw;
            }
            var tpOut = isData ? totalP.ToString() : Ctrl(totalP, divisor);
            var tcOut = isData ? totalC.ToString() : Ctrl(totalC, divisor);
            var tsOut = isData ? (totalP + totalC).ToString() : Ctrl(totalP + totalC, divisor);
            lines.Add($"{LblTotal};;{tpOut};{tcOut};{tsOut}");
            lines.Add("");
        }

        if (result.SkippedRecords > 0) lines.Add(SkippedLine(result.SkippedRecords));
        return string.Join("\n", lines);
    }

    // ── Declination Midpoints ─────────────────────────────────────────────────

    private string BuildDeclMidpointsCsv(DeclMidpointsResult result, int divisor)
    {
        var lines     = new List<string>();
        var colHeader = $"{T("factora")};{T("factorb")};{T("occupant")};{T("count")}";

        lines.Add(LblData);
        lines.Add(colHeader);
        foreach (var c in result.Counts) lines.Add($"{Name(c.FactorA)};{Name(c.FactorB)};{Name(c.Occupant)};{c.DataCount}");
        lines.Add($"{LblTotal};;;{result.Counts.Sum(c => c.DataCount)}");

        lines.Add("");
        lines.Add(LblControl);
        lines.Add(colHeader);
        foreach (var c in result.Counts) lines.Add($"{Name(c.FactorA)};{Name(c.FactorB)};{Name(c.Occupant)};{Ctrl(c.ControlCount, divisor)}");
        lines.Add($"{LblTotal};;;{Ctrl(result.Counts.Sum(c => c.ControlCount), divisor)}");

        if (result.SkippedRecords > 0) { lines.Add(""); lines.Add(SkippedLine(result.SkippedRecords)); }
        return string.Join("\n", lines);
    }

    // ── Out of Bounds ─────────────────────────────────────────────────────────

    private string BuildOobCsv(OobResult result, int divisor)
    {
        var lines     = new List<string>();
        var colHeader = $"{T("factor")};{T("count")}";

        lines.Add($"{T("obliquity")};{DecimalFormat.Fixed(result.Obliquity, 5)}");
        lines.Add("");

        lines.Add(LblData);
        lines.Add(colHeader);
        foreach (var c in result.Counts) lines.Add($"{Name(c.Factor)};{c.DataCount}");
        lines.Add($"{LblTotal};{result.Counts.Sum(c => c.DataCount)}");

        lines.Add("");
        lines.Add(LblControl);
        lines.Add(colHeader);
        foreach (var c in result.Counts) lines.Add($"{Name(c.Factor)};{Ctrl(c.ControlCount, divisor)}");
        lines.Add($"{LblTotal};{Ctrl(result.Counts.Sum(c => c.ControlCount), divisor)}");

        if (result.SkippedRecords > 0) { lines.Add(""); lines.Add(SkippedLine(result.SkippedRecords)); }
        return string.Join("\n", lines);
    }

    // ── Formatting helpers ────────────────────────────────────────────────────

    private static string FormatAngle(double angle)
    {
        var formatted = DecimalFormat.Significant(angle, 5);
        return formatted;
    }
}
