// PeriodDatesTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Windows.Input;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Periods.CyclesAstronomical;
using EnigmaWin.Sources.Features.Periods.CyclesAstronomical.UI;
using EnigmaWin.Sources.Features.Periods.CyclesWaves.UI;
using EnigmaWin.Sources.Features.Periods.Eclipses;
using EnigmaWin.Sources.Features.Periods.Eclipses.UI;
using EnigmaWin.Sources.Features.Periods.LongTimeEphemeris;
using EnigmaWin.Sources.Features.Periods.LongTimeEphemeris.UI;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWintest.TestSupport;

namespace EnigmaWinTest.Features.Periods;

/// <summary>The start and end date of all screens for periods are initially empty.</summary>
[TestFixture("cycles")]
[TestFixture("waves")]
[TestFixture("eclipses")]
[TestFixture("longtime")]
public class PeriodDatesTests(string screen)
{
    private object _vm = null!;

    [SetUp]
    public void SetUp()
    {
        SeTestSetup.Initialize();
        _vm = screen switch
        {
            "cycles"   => new AstronomicalCyclesScreenViewModel(new Rosetta(), new AstronomicalCyclesModel()),
            "waves"    => new WavesScreenViewModel(new Rosetta(), new WavesModel()),
            "eclipses" => new EclipsesInputViewModel(new Rosetta(), new EclipsesModel(), new ConfigContext()),
            _          => new LongTimeEphemerisInputViewModel(new Rosetta(), new LongTimeEphemerisModel(), new ConfigContext())
        };
        if (_vm is AstronomicalCyclesScreenViewModel cycles)
            cycles.FactorItems.Single(i => i.Factor == Factors.Mars).IsSelected = true;
    }

    private object? Get(string name) => _vm.GetType().GetProperty(name)!.GetValue(_vm);
    private void Set(string name, object? value) => _vm.GetType().GetProperty(name)!.SetValue(_vm, value);
    private bool CanCalculate => ((ICommand)Get("CalculateCommand")!).CanExecute(null);

    private void Enter(string date, string year, int? month, int? day)
    {
        Set(date + "YearText", year);
        Set(date + "Month", month);
        Set(date + "Day", day);
    }

    [Test]
    public void DatesAreInitiallyEmptyWithoutError()
    {
        Assert.Multiple(() =>
        {
            foreach (var date in new[] { "Start", "End" })
            {
                Assert.That(Get(date + "YearText"), Is.EqualTo(string.Empty));
                Assert.That(Get(date + "Month"), Is.Null);
                Assert.That(Get(date + "Day"), Is.Null);
                Assert.That(Get(date + "DateError"), Is.Null);
            }
            Assert.That(Get("DateOrderError"), Is.Null);
            Assert.That(CanCalculate, Is.False);
        });
    }

    [Test]
    public void CompleteDates_CanBeCalculated()
    {
        Enter("Start", "2024", 1, 1);
        Assert.That(CanCalculate, Is.False);
        Enter("End", "2025", 12, 31);
        Assert.That(CanCalculate, Is.True);
    }

    [TestCase("", 12, 31)]
    [TestCase("2025", null, 31)]
    [TestCase("2025", 12, null)]
    public void IncompleteDate_CannotBeCalculatedButGivesNoError(string year, int? month, int? day)
    {
        Enter("Start", "2024", 1, 1);
        Enter("End", year, month, day);
        Assert.That(CanCalculate, Is.False);
        Assert.That(Get("EndDateError"), Is.Null);
        Assert.That(Get("DateOrderError"), Is.Null);
    }

    [TestCase("abc", null, null)]
    [TestCase("2025", 2, 29)]
    public void InvalidDate_GivesError(string year, int? month, int? day)
    {
        Enter("End", year, month, day);
        Assert.That(Get("EndDateError"), Is.Not.Null);
        Assert.That(CanCalculate, Is.False);
    }

    [Test]
    public void EndBeforeStart_GivesError()
    {
        Enter("Start", "2025", 1, 1);
        Enter("End", "2024", 1, 1);
        Assert.That(Get("DateOrderError"), Is.Not.Null);
        Assert.That(CanCalculate, Is.False);
    }
}
