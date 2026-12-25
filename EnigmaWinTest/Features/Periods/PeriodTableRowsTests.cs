// PeriodTableRowsTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Periods.CyclesAstronomical.UI;
using EnigmaWin.Sources.Features.Periods.CyclesWaves.UI;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWinTest.Features.Periods;

/// <summary>The table rows are only built when the table is shown; the CSV export always has all rows.</summary>
[TestFixture]
public class PeriodTableRowsTests
{
    private static List<(double, double)> Series(double start) => [(2451545.0, start), (2451546.0, start + 1)];

    [Test]
    public void Cycles_RowsOnlyWhenTableIsShown()
    {
        var model = new AstronomicalCyclesModel
        {
            IsPairs = false,
            SingleResults = [(Factors.Sun, Series(10)), (Factors.Mars, Series(20))]
        };
        var vm = new CyclesChartViewModel(new Rosetta(), model);
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        Assert.That(vm.TableRows, Is.Empty);
        Assert.That(vm.BuildCsv().Split('\n', StringSplitOptions.RemoveEmptyEntries), Has.Length.EqualTo(3));

        vm.ShowTableCommand.Execute(null);

        Assert.That(changed, Does.Contain(nameof(vm.TableRows)));
        Assert.That(vm.TableRows, Has.Count.EqualTo(2));
        Assert.That(vm.TableRows[1].Values, Is.EqualTo(new double?[] { 11.0, 21.0 }));
    }

    [Test]
    public void Cycles_MissingDatesStayEmptyInTheRightRow()
    {
        var model = new AstronomicalCyclesModel
        {
            IsPairs = false,
            SingleResults = [(Factors.Chiron, [(2451546.0, 5.0)]), (Factors.Sun, Series(10))]
        };
        var vm = new CyclesChartViewModel(new Rosetta(), model);
        vm.ShowTableCommand.Execute(null);

        Assert.That(vm.TableRows[0].Values, Is.EqualTo(new double?[] { null, 10.0 }));
        Assert.That(vm.TableRows[1].Values, Is.EqualTo(new double?[] { 5.0, 11.0 }));
        Assert.That(vm.TableRows[0].FormattedValues[0], Is.EqualTo("—"));
    }

    [Test]
    public void Waves_RowsOnlyWhenTableIsShown()
    {
        var model = new WavesModel
        {
            SelectedFactors = [Factors.Jupiter],
            AllResults = new() { [Factors.Jupiter] = Series(10) }
        };
        var vm = new WavesChartViewModel(new Rosetta(), model);
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        Assert.That(vm.TableRows, Is.Empty);
        Assert.That(vm.BuildCsv().Split('\n', StringSplitOptions.RemoveEmptyEntries), Has.Length.EqualTo(3));

        vm.ShowTableCommand.Execute(null);

        Assert.That(changed, Does.Contain(nameof(vm.TableRows)));
        Assert.That(vm.TableRows, Has.Count.EqualTo(2));
        Assert.That(vm.TableRows[1].Values, Is.EqualTo(new double?[] { 11.0 }));
    }
}
