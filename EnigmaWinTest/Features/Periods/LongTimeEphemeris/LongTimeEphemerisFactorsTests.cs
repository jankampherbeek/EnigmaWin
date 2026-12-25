// LongTimeEphemerisFactorsTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Periods.LongTimeEphemeris;

namespace EnigmaWinTest.Features.Periods.LongTimeEphemeris;

[TestFixture]
public class LongTimeEphemerisFactorsTests
{
    [TestCase(ObserverPositions.Geocentric)]
    [TestCase(ObserverPositions.Heliocentric)]
    public void AvailableFactors_ContainNoFactorsThatDoNotApply(ObserverPositions observer) =>
        Assert.That(LongTimeEphemerisCalculator.AvailableFactors(observer)
            .Intersect(AstronCalcOrchestrator.NotApplicableFactors(observer)), Is.Empty);

    [Test]
    public void Heliocentric_HasEarthButNotTheFactorsOfCarteret()
    {
        var factors = LongTimeEphemerisCalculator.AvailableFactors(ObserverPositions.Heliocentric);
        Assert.That(factors, Does.Contain(Factors.Earth).And.Contain(Factors.Mars));
        Assert.That(factors, Does.Not.Contain(Factors.PersephoneCarteret).And.Not.Contain(Factors.VulcanusCarteret));
    }

    [Test]
    public void Geocentric_StillHasTheFactorsOfCarteret() =>
        Assert.That(LongTimeEphemerisCalculator.AvailableFactors(ObserverPositions.Geocentric),
            Does.Contain(Factors.PersephoneCarteret).And.Contain(Factors.VulcanusCarteret).And.Not.Contain(Factors.Earth));
}
