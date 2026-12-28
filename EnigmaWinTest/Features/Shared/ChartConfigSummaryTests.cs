// ChartConfigSummaryTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWin.Sources.Features.Shared.UI;
using EnigmaWintest.TestSupport;

namespace EnigmaWintest.Features.Shared;

/// <summary>The line with the most important calculation settings in the result screens.</summary>
[TestFixture]
public class ChartConfigSummaryTests
{
    private static readonly IRosetta Rosetta = new KeyRosetta();

    private static readonly CalculationConfig Special = CalculationConfig.Default with
    {
        Ayanamsha = Ayanamshas.Lahiri,
        ObserverPosition = ObserverPositions.Topocentric,
        ProjectionType = ProjectionTypes.ObliqueLongitude
    };

    [Test]
    public void Tropical_DoesNotMentionStandardProjection() =>
        Assert.That(ChartConfigSummary.Text(Rosetta, CalculationConfig.Default),
            Is.EqualTo("houses[enum.housesystem.placidus] \u00b7 enum.observerpos.geocentric \u00b7 shared.config.tropical"));

    [Test]
    public void Sidereal_MentionsAyanamshaAndObliqueLongitude() =>
        Assert.That(ChartConfigSummary.Text(Rosetta, Special),
            Is.EqualTo("houses[enum.housesystem.placidus] \u00b7 enum.observerpos.topocentric \u00b7 " +
                       "sidereal[enum.ayanamsha.lahiri] \u00b7 enum.projectiontype.obliquelongitude"));

    [Test]
    public void Basis_ReplacesSettingsTheScreenDoesNotUse()
    {
        Assert.Multiple(() =>
        {
            Assert.That(ChartConfigSummary.Text(Rosetta, Special, HouseSystems.Koch, ChartConfigBasis.TropicalGeocentric),
                Is.EqualTo("houses[enum.housesystem.koch] \u00b7 enum.observerpos.geocentric \u00b7 shared.config.tropical"));
            Assert.That(ChartConfigSummary.Text(Rosetta, Special, basis: ChartConfigBasis.Geocentric),
                Is.EqualTo("houses[enum.housesystem.placidus] \u00b7 enum.observerpos.geocentric \u00b7 sidereal[enum.ayanamsha.lahiri]"));
        });
    }

    [Test]
    public void SeveralCharts_GiveOneLinePerDifferentSetOfSettings()
    {
        var text = ChartConfigSummary.Text(Rosetta, [CalculationConfig.Default, Special, CalculationConfig.Default]);
        Assert.That(text.Split('\n'), Has.Length.EqualTo(2));
    }

    [Test]
    public void CalculatedChart_KeepsItsSettings()
    {
        SeTestSetup.Initialize();
        var chart = AstronCalcOrchestrator.PerformCalculation(new CalcRequest(
            2451545.0, [Factors.Sun], HouseSystems.Placidus.SeId(), 258, 52.0, 6.9, 0.0, Special));
        Assert.That(chart.CalculationConfig, Is.EqualTo(Special));
    }

    [TestCase("nl", "Tropisch")]
    [TestCase("en", "Tropical")]
    [TestCase("de", "Tropisch")]
    [TestCase("fr", "Tropical")]
    public void Texts_ExistInAllLanguages(string language, string tropical)
    {
        var previous = EnigmaWin.Sources.Features.Shared.Conversion.DecimalFormat.Language;
        try
        {
            var rosetta = new Rosetta();
            rosetta.SetLanguage(language);
            var text = ChartConfigSummary.Text(rosetta, Special);
            Assert.Multiple(() =>
            {
                Assert.That(ChartConfigSummary.Text(rosetta, CalculationConfig.Default), Does.EndWith(tropical));
                Assert.That(text, Does.Contain("(Lahiri)").And.Contain("Placidus"));
                Assert.That(text, Does.Not.Contain("not found").And.Not.Contain("{0}"));
            });
        }
        finally
        {
            EnigmaWin.Sources.Features.Shared.Conversion.DecimalFormat.Language = previous;
        }
    }

    private sealed class KeyRosetta : IRosetta
    {
        public void SetLanguage(string language) { }
        public string GetLanguage() => "en";
        public string GetText(RbFile file, string key) => key switch
        {
            "shared.config.houses"   => "houses[{0}]",
            "shared.config.sidereal" => "sidereal[{0}]",
            _ => key
        };
    }
}
