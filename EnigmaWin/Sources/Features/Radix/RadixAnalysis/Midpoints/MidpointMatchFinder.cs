// MidpointMatchFinder.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using EnigmaWin.Sources.Domain;

namespace EnigmaWin.Sources.Features.Radix.RadixAnalysis.Midpoints;

/// <summary>Finds all factors that are conjunct with a midpoint (or in a hard aspect within the chosen dial).</summary>
public static class MidpointMatchFinder
{
    public static List<MidpointMatch> Find(
        List<BaseMidpoint> baseMidpoints,
        List<(Factors Factor, double Longitude)> positions,
        MidpointDialType dialType,
        double orb)
    {
        var dialSize = dialType.DialSize();
        var matches = new List<MidpointMatch>();

        foreach (var midpoint in baseMidpoints)
        {
            var midPos = ReduceToDial(midpoint.Position, dialSize);
            // For Dial360, also check the antipodal (midpoint + 180°) so that
            // oppositions are found. Smaller dials (90°, 45°) don't need this:
            // all multiples of the dial size already reduce to the same position
            // via ReduceToDial, so adding a dialSize/2 check would incorrectly
            // match 45° separations in Dial90 and 22.5° separations in Dial45.
            double? midPosAntipodal = dialType == MidpointDialType.Dial360
                ? (midPos + 180.0) % 360.0
                : null;
            foreach (var (factor, longitude) in positions)
            {
                var factorPos = ReduceToDial(longitude, dialSize);
                var deviation = ShortestDeviation(midPos, factorPos, dialSize);
                if (midPosAntipodal is { } antipodal)
                    deviation = Math.Min(deviation, ShortestDeviation(antipodal, factorPos, dialSize));
                if (deviation <= orb)
                {
                    matches.Add(new MidpointMatch(
                        Factor1:          midpoint.Factor1,
                        Factor2:          midpoint.Factor2,
                        MidpointPosition: midpoint.Position,
                        MatchingFactor:   factor,
                        MatchingPosition: longitude,
                        ActualOrb:        deviation,
                        MaxOrb:           orb));
                }
            }
        }

        return [.. matches.OrderBy(m => m.ActualOrb)];
    }

    private static double ReduceToDial(double longitude, double dialSize) => longitude % dialSize;

    private static double ShortestDeviation(double pos1, double pos2, double dialSize)
    {
        var small = Math.Min(pos1, pos2);
        var large = Math.Max(pos1, pos2);
        var diff = large - small;
        return diff >= dialSize / 2.0 ? dialSize - diff : diff;
    }
}
