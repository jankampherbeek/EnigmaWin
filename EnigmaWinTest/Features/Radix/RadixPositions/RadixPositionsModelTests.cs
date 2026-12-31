// RadixPositionsModelTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Collections.Generic;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Radix.RadixPositions.UI;

namespace EnigmaWintest.Features.Radix.RadixPositions;

[TestFixture]
public class RadixPositionsModelTests
{
    private static FullChart ChartWithSun(double speed)
    {
        var ecliptical = new MainAstronomicalPosition(100.0, 0.0, 1.0, MainPosSpeed: speed);
        var equatorial = new MainAstronomicalPosition(100.0, 0.0, 1.0);
        var coordinates = new Dictionary<Factors, FullFactorPosition>
        {
            [Factors.Sun] = new([ecliptical], [equatorial], [new HorizontalPosition(0, 0)])
        };
        var cusp   = new FullCuspPosition(0, 0, 0, new HorizontalPosition(0, 0));
        var houses = new HousePositions([], cusp, cusp, cusp, cusp);
        return new FullChart(coordinates, houses, 0, 0, 23.44);
    }

    private static string SpeedOfSun(double speed, CalculationConfig? config = null)
    {
        var (planetRows, _) = new RadixPositionsModel().BuildRows(ChartWithSun(speed), calculationConfig: config);
        return planetRows.Single().Speed;
    }

    // Average speed of the Sun is 0.985555; default stationary is 10%, slow is 20%.
    [TestCase(1.0, "")]
    [TestCase(-1.0, "R")]
    [TestCase(0.15, "L")]
    [TestCase(-0.15, "LR")]
    [TestCase(0.05, "SD")]
    [TestCase(-0.05, "SR")]
    public void BuildRows_ShowsAbbreviationOfSpeedType(double speed, string expected)
    {
        Assert.That(SpeedOfSun(speed), Is.EqualTo(expected));
    }

    [Test]
    public void BuildRows_UsesPercentagesFromConfig()
    {
        var config = CalculationConfig.Default with { SlowPercentage = 60 };
        Assert.That(SpeedOfSun(0.5, config), Is.EqualTo("L"));
    }

    [TestCase(Factors.Ascendant)]
    [TestCase(Factors.Mc)]
    [TestCase(Factors.EastPoint)]
    [TestCase(Factors.Vertex)]
    public void BuildRows_ShowsSelectedAngularPointWithoutSpeed(Factors factor)
    {
        var factorConfig = new FactorConfig([new FactorSettings(factor, IsUsed: true, IsDrawn: true)]);
        var (planetRows, _) = new RadixPositionsModel().BuildRows(ChartWithSun(-1.0), factorConfig);

        Assert.That(planetRows, Has.Count.EqualTo(1));
        Assert.That(planetRows[0].Speed, Is.Empty);
    }

    [Test]
    public void BuildRows_DoesNotShowAngularPointThatIsNotSelected()
    {
        var factorConfig = new FactorConfig([new FactorSettings(Factors.Vertex, IsUsed: false, IsDrawn: false)]);
        var (planetRows, _) = new RadixPositionsModel().BuildRows(ChartWithSun(1.0), factorConfig);

        Assert.That(planetRows, Is.Empty);
    }
}
