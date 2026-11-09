// ReferenceChartTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWintest.TestSupport;

namespace EnigmaWintest.Features.AstronCalc;

/// <summary>
/// Compares complete chart calculations with the charts in Fixtures/ReferenceCharts.json.
/// The file is shared with the Apple project, so both apps are checked against the same values.
/// Adding a chart: add a case with "expected": null and run the tests. The test fails and prints the
/// calculated values; check them against an independent source, paste them into the file as "expected"
/// and set "verified" and "source" accordingly.
/// </summary>
[TestFixture]
[Category(SeTestSetup.Integration)]
[Category(SeTestSetup.Reference)]
public class ReferenceChartTests
{
    private static IEnumerable<ReferenceChartCase> Cases() => ReferenceChartFile.Load().Cases;

    /// <summary>
    /// Factors where the shared (Apple) baseline is known to be wrong, so Windows cannot match it.
    /// They are reported as a warning instead of a failure; remove an entry once the baseline is corrected.
    /// </summary>
    private static readonly Dictionary<(string CaseId, string Factor), string> KnownBaselineErrors = new()
    {
        [("buenos-aires-1986-regiomontanus", "northNode")] =
            "The Apple app calculates the mean node for northNode even when lunarNodeType is trueNode " +
            "(Factors.swift: seId 10), so the baseline contains the mean node. EnigmaWin calculates the true node."
    };

    [SetUp]
    public void SetUp() => SeTestSetup.Initialize();

    [Test]
    public void FixtureFileIsReadable()
    {
        var cases = ReferenceChartFile.Load().Cases;
        Assert.That(cases, Is.Not.Empty);
        Assert.That(cases.Select(c => c.Id), Is.Unique, "Case ids must be unique");
    }

    [TestCaseSource(nameof(Cases))]
    public void ChartMatchesReference(ReferenceChartCase reference)
    {
        var id = reference.Id;
        var request = reference.Input.CalcRequest();
        var chart = AstronCalcOrchestrator.PerformCalculation(request);
        var actual = ReferenceChartExpected.FromChart(chart, request.ConfigData.HouseSystem);

        if (reference.Expected is not { } expected)
        {
            Assert.Fail($"Reference case '{id}' has no expected values. Calculated values:\n{ReferenceChartFile.ToJson(actual)}");
            return;
        }
        var tolerance = reference.Tolerance ?? new ReferenceTolerance();

        Assert.Multiple(() =>
        {
            Assert.That(actual.JulianDay, Is.EqualTo(expected.JulianDay).Within(1e-8), $"[{id}] Julian Day");
            Assert.That(actual.Obliquity, Is.EqualTo(expected.Obliquity).Within(tolerance.Positions), $"[{id}] obliquity");
            Assert.That(actual.OmittedFactors, Is.EqualTo(expected.OmittedFactors.Order(StringComparer.Ordinal)), $"[{id}] omitted factors");
            if (expected.SkippedFactors is { } expectedSkipped)
                Assert.That(actual.SkippedFactors, Is.EqualTo(expectedSkipped.Order(StringComparer.Ordinal)), $"[{id}] skipped factors");
            Assert.That(actual.Factors.Keys, Is.EquivalentTo(expected.Factors.Keys), $"[{id}] calculated factors");

            foreach (var (name, exp) in expected.Factors.OrderBy(kv => kv.Key, StringComparer.Ordinal))
            {
                if (!actual.Factors.TryGetValue(name, out var act)) continue;
                if (KnownBaselineErrors.TryGetValue((id, name), out var reason))
                {
                    Assert.Warn($"[{id}] {name} not compared: {reason}");
                    continue;
                }
                ExpectAngle(act.Longitude, exp.Longitude, tolerance.Positions, $"[{id}] {name} longitude");
                ExpectValue(act.Latitude, exp.Latitude, tolerance.Positions, $"[{id}] {name} latitude");
                ExpectValue(act.LongitudeSpeed, exp.LongitudeSpeed, tolerance.Speeds, $"[{id}] {name} speed");
                ExpectAngle(act.RightAscension, exp.RightAscension, tolerance.Positions, $"[{id}] {name} right ascension");
                ExpectValue(act.Declination, exp.Declination, tolerance.Positions, $"[{id}] {name} declination");
            }

            if (reference.KnownIssue is not null)
            {
                // Houses of this case are wrong at the moment; a separate test covers the bug.
                Assert.That(expected.Houses, Is.Null, $"[{id}] a case with a known issue must not contain expected houses");
                return;
            }
            Assert.That(actual.Houses is null, Is.EqualTo(expected.Houses is null), $"[{id}] houses present");
            if (actual.Houses is { } actHouses && expected.Houses is { } expHouses)
            {
                Assert.That(actHouses.Cusps, Has.Count.EqualTo(expHouses.Cusps.Count), $"[{id}] number of cusps");
                for (var i = 0; i < Math.Min(actHouses.Cusps.Count, expHouses.Cusps.Count); i++)
                    ExpectAngle(actHouses.Cusps[i], expHouses.Cusps[i], tolerance.Houses, $"[{id}] cusp {i + 1}");
                ExpectAngle(actHouses.Ascendant, expHouses.Ascendant, tolerance.Houses, $"[{id}] ascendant");
                ExpectAngle(actHouses.Midheaven, expHouses.Midheaven, tolerance.Houses, $"[{id}] midheaven");
            }
        });
    }

    private static void ExpectAngle(double actual, double expected, double tolerance, string label)
    {
        var diff = SeTestSetup.AngularDifference(actual, expected);
        Assert.That(diff, Is.LessThanOrEqualTo(tolerance),
            $"{label}: expected {expected}, got {actual} (difference {diff * 3600:F3}″)");
    }

    private static void ExpectValue(double actual, double expected, double tolerance, string label)
    {
        var diff = Math.Abs(actual - expected);
        Assert.That(diff, Is.LessThanOrEqualTo(tolerance), $"{label}: expected {expected}, got {actual} (difference {diff})");
    }
}
