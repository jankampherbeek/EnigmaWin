// AstronomicalCyclesScreenViewModelTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Periods.CyclesAstronomical;
using EnigmaWin.Sources.Features.Periods.CyclesAstronomical.UI;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWintest.TestSupport;

namespace EnigmaWinTest.Features.Periods.CyclesAstronomical;

/// <summary>Selection of factors and coordinates for the observer position.</summary>
[TestFixture]
public class AstronomicalCyclesScreenViewModelTests
{
    private AstronomicalCyclesScreenViewModel _vm = null!;

    [SetUp]
    public void SetUp()
    {
        SeTestSetup.Initialize();
        _vm = new AstronomicalCyclesScreenViewModel(new Rosetta(), new AstronomicalCyclesModel());
    }

    private FactorItem Item(Factors factor) => _vm.FactorItems.Single(i => i.Factor == factor);

    [Test]
    public void Geocentric_OnlyEarthIsDisabled()
    {
        Assert.That(_vm.FactorItems.Where(i => !i.IsEnabled).Select(i => i.Factor), Is.EqualTo(new[] { Factors.Earth }));
        Assert.That(_vm.AvailableCoordinates.Select(c => c.Value), Is.EquivalentTo(Enum.GetValues<Coordinates>()));
    }

    [Test]
    public void Heliocentric_DisablesGeocentricFactorsAndEnablesEarth()
    {
        _vm.ObserverPosition = ObserverPositions.Heliocentric;

        Factors[] expected =
        [
            Factors.Sun, Factors.Moon, Factors.NorthNode, Factors.SouthNode,
            Factors.ApogeeMean, Factors.ApogeeKoch, Factors.ApogeeInterpolated, Factors.ApogeeDuval,
            Factors.PersephoneCarteret, Factors.VulcanusCarteret,
            Factors.Priapus, Factors.PriapusKoch, Factors.PriapusDuval, Factors.PriapusInterpolated,
            Factors.Dragon, Factors.Beast, Factors.BlackSun, Factors.Diamond
        ];
        Assert.That(_vm.FactorItems.Where(i => !i.IsEnabled).Select(i => i.Factor), Is.EquivalentTo(expected));
        Assert.That(Item(Factors.Earth).IsEnabled, Is.True);
        Assert.That(_vm.AllFactorChoices.Where(c => !c.IsEnabled).Select(c => c.Factor!.Value), Is.EquivalentTo(expected));
    }

    [Test]
    public void Heliocentric_HasNoDeclinationOrRightAscension()
    {
        _vm.SelectedCoordinate = Coordinates.Declination;
        _vm.ObserverPosition = ObserverPositions.Heliocentric;

        Assert.That(_vm.AvailableCoordinates.Select(c => c.Value),
            Is.EquivalentTo(new[] { Coordinates.Longitude, Coordinates.Latitude, Coordinates.Distance }));
        Assert.That(_vm.SelectedCoordinate, Is.EqualTo(Coordinates.Longitude));
    }

    [Test]
    public void ChangeOfObserver_OnlyDeselectsFactorsThatDoNotApply()
    {
        Item(Factors.Sun).IsSelected = true;
        Item(Factors.Mars).IsSelected = true;
        foreach (var (a, b) in new[] { (Factors.Sun, Factors.Mars), (Factors.Venus, Factors.Mars) })
        {
            _vm.PendingChoiceA = _vm.AllFactorChoices.Single(c => c.Factor == a);
            _vm.PendingChoiceB = _vm.AllFactorChoices.Single(c => c.Factor == b);
            _vm.AddPairCommand.Execute(null);
        }
        _vm.PendingChoiceA = _vm.AllFactorChoices.Single(c => c.Factor == Factors.Moon);

        _vm.ObserverPosition = ObserverPositions.Heliocentric;

        Assert.That(_vm.FactorItems.Where(i => i.IsSelected).Select(i => i.Factor), Is.EqualTo(new[] { Factors.Mars }));
        Assert.That(_vm.FactorPairs.Select(p => p.Factor1), Is.EqualTo(new[] { Factors.Venus }));
        Assert.That(_vm.PendingChoiceA, Is.Null);
    }

    [Test]
    public void Heliocentric_EnabledFactorsHaveAPosition()
    {
        _vm.ObserverPosition = ObserverPositions.Heliocentric;
        Assert.Multiple(() =>
        {
            foreach (var factor in _vm.FactorItems.Where(i => i.IsEnabled).Select(i => i.Factor))
                Assert.That(Position(factor, ObserverPositions.Heliocentric), Is.Not.EqualTo(0.0), factor.ToString());
        });
    }

    [Test]
    public void Heliocentric_EarthIsOppositeTheGeocentricSun()
    {
        var earth = Position(Factors.Earth, ObserverPositions.Heliocentric);
        var sun = Position(Factors.Sun, ObserverPositions.Geocentric);
        // Aberration and light time give a difference of about 0.006 degrees.
        Assert.That(Math.Abs((earth - sun + 360.0) % 360.0 - 180.0), Is.LessThan(0.02));
    }

    private static double Position(Factors factor, ObserverPositions observer) =>
        PeriodCalculator.PerformCalculation(new PeriodCalculatorRequest(
            factor, 1, 2451545.0, 2451545.0, Coordinates.Longitude, Ayanamshas.Tropical, observer))[0].Item2;
}
