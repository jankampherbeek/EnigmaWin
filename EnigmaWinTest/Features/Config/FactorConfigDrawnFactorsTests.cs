// FactorConfigDrawnFactorsTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Config;

namespace EnigmaWintest.Features.Config;

/// <summary>Tests for FactorConfig.DrawnFactors.</summary>
[TestFixture]
public class FactorConfigDrawnFactorsTests
{
    [Test]
    public void DrawnFactors_ContainsOnlyFactorsThatAreUsedAndDrawn()
    {
        var config = new FactorConfig(
        [
            new FactorSettings(Factors.Sun,     IsUsed: true,  IsDrawn: true),
            new FactorSettings(Factors.Moon,    IsUsed: true,  IsDrawn: false),
            new FactorSettings(Factors.Mercury, IsUsed: false, IsDrawn: true),
            new FactorSettings(Factors.Venus,   IsUsed: false, IsDrawn: false)
        ]);

        Assert.That(config.DrawnFactors(), Is.EquivalentTo(new[] { Factors.Sun }));
    }
}
