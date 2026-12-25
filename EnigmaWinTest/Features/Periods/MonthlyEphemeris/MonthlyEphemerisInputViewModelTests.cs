// MonthlyEphemerisInputViewModelTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Periods.MonthlyEphemeris;
using EnigmaWin.Sources.Features.Periods.MonthlyEphemeris.UI;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWintest.TestSupport;

namespace EnigmaWinTest.Features.Periods.MonthlyEphemeris;

/// <summary>The factors that can be selected depend on the observer position.</summary>
[TestFixture]
public class MonthlyEphemerisInputViewModelTests
{
    private MonthlyEphemerisInputViewModel _vm = null!;
    private MonthlyEphemerisModel _model = null!;

    [SetUp]
    public void SetUp()
    {
        SeTestSetup.Initialize();
        _model = new MonthlyEphemerisModel();
        _vm = new MonthlyEphemerisInputViewModel(new Rosetta(), _model, new ConfigContext());
    }

    private IEnumerable<Factors> Shown => _vm.FactorItems.Select(i => i.Factor);
    private IEnumerable<Factors> Selected => _vm.FactorItems.Where(i => i.IsSelected).Select(i => i.Factor);

    [Test]
    public void Geocentric_HasSunButNoEarth()
    {
        Assert.That(Shown, Does.Contain(Factors.Sun).And.Not.Contain(Factors.Earth));
        Assert.That(Selected, Does.Contain(Factors.Sun));
    }

    [Test]
    public void Heliocentric_HasEarthAndOnlyFactorsThatApply()
    {
        _vm.IsHeliocentric = true;

        Assert.That(Shown, Does.Contain(Factors.Earth));
        Assert.That(Shown.Intersect(AstronCalcOrchestrator.NotApplicableFactors(ObserverPositions.Heliocentric)), Is.Empty);
        Assert.That(_model.Factors, Is.EqualTo(Selected).And.Not.Empty);
    }

    [Test]
    public void ChangeOfObserver_KeepsTheSelectionOfOtherFactors()
    {
        foreach (var item in _vm.FactorItems) item.IsSelected = item.Factor is Factors.Sun or Factors.Mars;

        _vm.IsHeliocentric = true;
        Assert.That(Selected, Is.EqualTo(new[] { Factors.Mars }));

        _vm.IsGeocentric = true;
        Assert.That(Selected, Is.EqualTo(new[] { Factors.Mars }));
    }
}
