// UnaspectWorker.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Research.Pipeline;

namespace EnigmaWin.Sources.Features.Research.Analysis;

// ── Result types ──────────────────────────────────────────────────────────────

/// <summary>Count of unaspected occurrences for one factor, split by data group.</summary>
public sealed record UnaspectCount(Factors Factor, int DataCount, int ControlCount);

/// <summary>Full result of an UnaspectWorker run.</summary>
public sealed record UnaspectResult(IReadOnlyList<UnaspectCount> Counts, int SkippedRecords);

// ── Errors ────────────────────────────────────────────────────────────────────

public enum UnaspectWorkerError { EclipticalNotEnabled, FileNotMapped, NoAspectsConfigured }

public sealed class UnaspectWorkerException(UnaspectWorkerError error)
    : Exception($"UnaspectWorker error: {error}") { public UnaspectWorkerError Error => error; }

// ── Worker ────────────────────────────────────────────────────────────────────

/// <summary>Reads results.bin and counts how many times each enabled factor is unaspected —
/// i.e. forms no aspect (within orb) with any other enabled factor — separately for
/// real-data and control-group records.
/// The maximum orb per combination is the same as for the aspects inquiry:
/// baseOrb × aspect orb fraction × max(orb fraction factor 1, orb fraction factor 2).
/// Pairs with an implicit aspect (e.g. North and South Node) are ignored.</summary>
public sealed class UnaspectWorker
{
    private readonly ResultsBinaryFile    _binaryFile;
    private readonly ResearchConfig       _config;
    private readonly IReadOnlyList<double> _aspectAngles;
    private readonly IReadOnlyList<double> _aspectOrbFractions;
    private readonly IReadOnlyDictionary<Factors, double> _factorOrbFractions;
    private readonly double _baseOrb;

    /// <param name="aspectOrbFractions">Orb fraction (orb percentage / 100) per aspect, in the same order as aspectAngles.</param>
    /// <param name="factorOrbFractions">Orb fraction per factor. Missing factors use 1.0.</param>
    /// <param name="baseOrb">Base orb in degrees.</param>
    public UnaspectWorker(ResultsBinaryFile binaryFile, ResearchConfig config,
                          IReadOnlyList<double> aspectAngles, IReadOnlyList<double> aspectOrbFractions,
                          IReadOnlyDictionary<Factors, double> factorOrbFractions, double baseOrb)
    {
        _binaryFile         = binaryFile;
        _config             = config;
        _aspectAngles       = aspectAngles;
        _aspectOrbFractions = aspectOrbFractions;
        _factorOrbFractions = factorOrbFractions;
        _baseOrb            = baseOrb;
    }

    public UnaspectResult Run()
    {
        if (!_config.UseEcliptical)   throw new UnaspectWorkerException(UnaspectWorkerError.EclipticalNotEnabled);
        if (_aspectAngles.Count == 0) throw new UnaspectWorkerException(UnaspectWorkerError.NoAspectsConfigured);

        var layouts     = _config.FactorLayoutsInStandardOrder;
        var recordCount = (int)_binaryFile.RecordCount;
        var n = layouts.Count;

        var dataCounts    = new int[n];
        var controlCounts = new int[n];
        var skipped = 0;
        var implicitPair = new bool[n, n];
        for (var i = 0; i < n; i++)
            for (var j = 0; j < n; j++)
                implicitPair[i, j] = ImplicitAspects.IsImplicit(layouts[i].Factor, layouts[j].Factor);
        var factorFractions = layouts.Select(l => _factorOrbFractions.TryGetValue(l.Factor, out var f) ? f : 1.0).ToArray();
        var aspectFractions = Enumerable.Range(0, _aspectAngles.Count)
            .Select(k => k < _aspectOrbFractions.Count ? _aspectOrbFractions[k] : 1.0).ToArray();

        for (var position = 0; position < recordCount; position++)
        {
            bool isData; byte[] regionData;
            try { var rec = _binaryFile.ReadRecord(position); isData = rec.IsData; regionData = rec.Data; }
            catch { skipped++; continue; }
            var longitudes = new double?[n];
            for (var fi = 0; fi < n; fi++)
            {
                var layout = layouts[fi];
                if (!layout.HasEcliptical) continue;
                try
                {
                    var lon = ResultsBinaryFile.ReadPosition(regionData, layout.ByteOffset);
                    longitudes[fi] = ((lon % 360) + 360) % 360;
                }
                catch { /* leave null */ }
            }

            for (var i = 0; i < n; i++)
            {
                if (longitudes[i] is not { } lonI) continue;

                var isUnaspected = true;
                for (var j = 0; j < n && isUnaspected; j++)
                {
                    if (j == i || implicitPair[i, j] || longitudes[j] is not { } lonJ) continue;
                    var arc = ShortestArc(lonI, lonJ);
                    var factorFraction = Math.Max(factorFractions[i], factorFractions[j]);
                    for (var k = 0; k < _aspectAngles.Count; k++)
                    {
                        if (Math.Abs(arc - _aspectAngles[k]) <= _baseOrb * factorFraction * aspectFractions[k])
                        { isUnaspected = false; break; }
                    }
                }

                if (isUnaspected)
                {
                    if (isData) dataCounts[i]++;
                    else        controlCounts[i]++;
                }
            }
        }

        var counts = new List<UnaspectCount>(n);
        for (var fi = 0; fi < n; fi++)
            counts.Add(new UnaspectCount(layouts[fi].Factor, dataCounts[fi], controlCounts[fi]));

        return new UnaspectResult(counts, skipped);
    }

    private static double ShortestArc(double a, double b)
    {
        var diff = Math.Abs(a - b) % 360;
        return diff > 180 ? 360 - diff : diff;
    }
}
