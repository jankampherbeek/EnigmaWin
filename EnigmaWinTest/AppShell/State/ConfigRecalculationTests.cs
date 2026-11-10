// ConfigRecalculationTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Linq;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWintest.TestSupport;

namespace EnigmaWintest.AppShell.State;

/// <summary>
/// Checks that the charts in the session are recalculated after the calculation settings of the
/// active configuration change, as in the Apple version.
/// </summary>
[TestFixture]
public class ConfigRecalculationTests
{
    private const double JulianDay = 2451545.0;   // 2000-01-01 12:00 UT
    private const double Latitude  = 52.0;
    private const double Longitude = 6.9;

    // ── ConfigContext ───────────────────────────────────────────────────────

    [Test]
    public void ChangedLunarNodeType_InPlace_RaisesEvent()
    {
        var context = new ConfigContext();
        var config  = UserConfiguration.Default;
        context.ActiveConfig = config;
        var raised = 0;
        context.CalculationSettingsChanged += (_, _) => raised++;

        // The config sections edit the object in place and assign the same instance again.
        config.CalculationConfig = config.CalculationConfig with { LunarNodeType = LunarNodeTypes.TrueNode };
        context.ActiveConfig = config;

        Assert.That(raised, Is.EqualTo(1));
    }

    [Test]
    public void ChangedFactorSelection_RaisesEvent()
    {
        var context = new ConfigContext();
        var config  = UserConfiguration.Default;
        context.ActiveConfig = config;
        var raised = 0;
        context.CalculationSettingsChanged += (_, _) => raised++;

        var settings = config.FactorConfig.Settings
            .Select(s => s.Factor == Factors.Moon ? s with { IsUsed = !s.IsUsed } : s)
            .ToList();
        config.FactorConfig = new FactorConfig(settings);
        context.ActiveConfig = config;

        Assert.That(raised, Is.EqualTo(1));
    }

    [Test]
    public void UnchangedCalculationSettings_DoNotRaiseEvent()
    {
        var context = new ConfigContext();
        var config  = UserConfiguration.Default;
        context.ActiveConfig = config;
        var raised = 0;
        context.CalculationSettingsChanged += (_, _) => raised++;

        config.Language = "nl";
        context.ActiveConfig = config;

        Assert.That(raised, Is.EqualTo(0));
    }

    // ── ChartSession ────────────────────────────────────────────────────────

    [Test]
    [Category(SeTestSetup.Integration)]
    public void RecalculateAll_UsesNewSettings_AndKeepsIdentityAndSelection()
    {
        SeTestSetup.Initialize();
        var meanConfig = CalculationConfig.Default;
        var trueConfig = meanConfig with { LunarNodeType = LunarNodeTypes.TrueNode };
        Factors[] factors = [Factors.Sun, Factors.NorthNode, Factors.SouthNode];

        var session = new ChartSession();
        session.Add("First",  Calculate(JulianDay,       factors, meanConfig), Latitude, Longitude, 0.0);
        session.Add("Second", Calculate(JulianDay + 100, factors, meanConfig), Latitude, Longitude, 0.0);
        var first = session.Charts[0];
        session.Select(first);

        session.RecalculateAll(factors, trueConfig);

        var expected = Calculate(JulianDay, factors, trueConfig);
        var updated  = session.Charts[0];
        Assert.Multiple(() =>
        {
            Assert.That(session.Charts, Has.Count.EqualTo(2));
            Assert.That(updated.Id,   Is.EqualTo(first.Id));
            Assert.That(updated.Name, Is.EqualTo("First"));
            Assert.That(session.Selected?.Id, Is.EqualTo(first.Id));
            Assert.That(session.SelectedChart, Is.SameAs(updated.Chart));
            Assert.That(updated.Chart.JulianDay, Is.EqualTo(JulianDay));
            Assert.That(session.Charts[1].Chart.JulianDay, Is.EqualTo(JulianDay + 100));
            Assert.That(Lon(updated.Chart, Factors.NorthNode), Is.EqualTo(Lon(expected, Factors.NorthNode)).Within(1e-9));
            Assert.That(Lon(updated.Chart, Factors.SouthNode), Is.EqualTo(Lon(expected, Factors.SouthNode)).Within(1e-9));
            Assert.That(Lon(updated.Chart, Factors.NorthNode), Is.Not.EqualTo(Lon(first.Chart, Factors.NorthNode)).Within(1e-6));
        });
    }

    private static FullChart Calculate(double jd, Factors[] factors, CalculationConfig config) =>
        AstronCalcOrchestrator.PerformCalculation(new CalcRequest(
            jd, factors.ToList(), config.HouseSystem.SeId(), 258, Latitude, Longitude, 0.0, config));

    private static double Lon(FullChart chart, Factors factor) =>
        chart.Coordinates[factor].Ecliptical[0].MainPos;
}
