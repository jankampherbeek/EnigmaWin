// MidpointsWorker.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Research.Pipeline;

namespace EnigmaWin.Sources.Features.Research.Analysis;

// ── Result types ──────────────────────────────────────────────────────────────

/// <summary>Count of an occupied midpoint (factorA/factorB midpoint occupied by factorC).</summary>
public sealed record MidpointCount(
    Factors FactorA,
    Factors FactorB,
    Factors Occupant,
    int DialSize,
    int DataCount,
    int ControlCount);

/// <summary>Full result of a MidpointsWorker run.</summary>
public sealed record MidpointsResult(IReadOnlyList<MidpointCount> Counts, int SkippedRecords);

// ── Errors ────────────────────────────────────────────────────────────────────

public enum MidpointsWorkerError { EclipticalNotEnabled, FileNotMapped, NoDialSizesConfigured }

public sealed class MidpointsWorkerException(MidpointsWorkerError error)
    : Exception($"MidpointsWorker error: {error}") { public MidpointsWorkerError Error => error; }

// ── Worker ────────────────────────────────────────────────────────────────────

/// <summary>Reads results.bin and counts occupied midpoints on one or more dial sizes.
/// For dial d: compute the midpoint of A and B in 360° as (lonA + lonB) / 2, reduce it mod d, and
/// check if factorC's longitude (also reduced mod d) is within orb of that midpoint. Both the midpoint
/// and the opposite point count: in the 360° dial the opposite point is checked separately, in the
/// 90° and 45° dials it coincides with the midpoint.</summary>
public sealed class MidpointsWorker
{
    private readonly ResultsBinaryFile         _binaryFile;
    private readonly ResearchConfig            _config;
    private readonly IReadOnlyList<int>        _dialSizes;
    private readonly IReadOnlyDictionary<int, double> _orbsPerDialSize;

    public MidpointsWorker(ResultsBinaryFile binaryFile, ResearchConfig config,
                           IReadOnlyList<int> dialSizes, IReadOnlyDictionary<int, double> orbsPerDialSize)
    {
        _binaryFile      = binaryFile;
        _config          = config;
        _dialSizes       = dialSizes;
        _orbsPerDialSize = orbsPerDialSize;
    }

    public MidpointsResult Run()
    {
        if (!_config.UseEcliptical) throw new MidpointsWorkerException(MidpointsWorkerError.EclipticalNotEnabled);
        if (_dialSizes.Count == 0)  throw new MidpointsWorkerException(MidpointsWorkerError.NoDialSizesConfigured);

        var layouts     = _config.FactorLayoutsInStandardOrder;
        var recordCount = (int)_binaryFile.RecordCount;
        var n = layouts.Count;

        var dataCounts    = new Dictionary<FourKey, int>();
        var controlCounts = new Dictionary<FourKey, int>();
        var skipped = 0;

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

            for (var di = 0; di < _dialSizes.Count; di++)
            {
                var dial = _dialSizes[di];
                var d    = (double)dial;
                var orb  = _orbsPerDialSize.TryGetValue(dial, out var o) ? o : 1.5;

                for (var a = 0; a < n; a++)
                {
                    if (longitudes[a] is not { } lonA) continue;
                    for (var b = a + 1; b < n; b++)
                    {
                        if (longitudes[b] is not { } lonB) continue;
                        // The midpoint is calculated in 360° and only then reduced to the dial.
                        // In the 360° dial the opposite point (midpoint + 180°) is also checked.
                        // In the 90° and 45° dials the opposite point coincides with the midpoint
                        // after reduction, so it is included automatically. Reducing the longitudes
                        // before averaging would add a spurious point at half the dial size.
                        var mid1 = ((lonA + lonB) / 2) % d;
                        double? mid2 = dial == 360 ? (mid1 + 180) % 360 : null;
                        for (var c = 0; c < n; c++)
                        {
                            if (longitudes[c] is not { } lonC) continue;
                            var rc        = lonC % d;
                            var deviation = Math.Min(Math.Abs(rc - mid1), d - Math.Abs(rc - mid1));
                            if (mid2 is { } m2)
                                deviation = Math.Min(deviation, Math.Min(Math.Abs(rc - m2), d - Math.Abs(rc - m2)));
                            if (deviation <= orb)
                            {
                                var key = new FourKey(a, b, c, di);
                                if (isData)
                                {
                                    dataCounts.TryGetValue(key, out var existing);
                                    dataCounts[key] = existing + 1;
                                }
                                else
                                {
                                    controlCounts.TryGetValue(key, out var existing);
                                    controlCounts[key] = existing + 1;
                                }
                            }
                        }
                    }
                }
            }
        }

        var counts = new List<MidpointCount>();
        foreach (var (key, dc) in dataCounts)
        {
            controlCounts.TryGetValue(key, out var cc);
            counts.Add(new MidpointCount(layouts[key.A].Factor, layouts[key.B].Factor,
                                         layouts[key.C].Factor, _dialSizes[key.D], dc, cc));
        }
        foreach (var (key, cc) in controlCounts)
        {
            if (!dataCounts.ContainsKey(key))
                counts.Add(new MidpointCount(layouts[key.A].Factor, layouts[key.B].Factor,
                                             layouts[key.C].Factor, _dialSizes[key.D], 0, cc));
        }
        counts.Sort((x, y) =>
        {
            var cmp = x.FactorA.StandardIndex().CompareTo(y.FactorA.StandardIndex());
            if (cmp != 0) return cmp;
            cmp = x.FactorB.StandardIndex().CompareTo(y.FactorB.StandardIndex());
            return cmp != 0 ? cmp : x.Occupant.StandardIndex().CompareTo(y.Occupant.StandardIndex());
        });
        return new MidpointsResult(counts, skipped);
    }

    private readonly record struct FourKey(int A, int B, int C, int D);
}
