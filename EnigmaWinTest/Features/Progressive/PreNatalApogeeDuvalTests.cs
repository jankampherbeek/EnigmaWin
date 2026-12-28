// PreNatalApogeeDuvalTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Progressive.PreNatal;
using EnigmaWintest.TestSupport;

namespace EnigmaWintest.Features.Progressive;

/// <summary>The apogee according to Duval is not supported by the SE; Prenatal must use its formula, always tropical.</summary>
[TestFixture]
[Category(SeTestSetup.Integration)]
public class PreNatalApogeeDuvalTests
{
    private const double NatalJd = 2455197.5;
    private const double ConceptionJd = NatalJd - 273.217;

    private static readonly CalculationConfig Config =
        CalculationConfig.Default with { HouseSystem = HouseSystems.Placidus, Ayanamsha = Ayanamshas.Tropical };

    [SetUp]
    public void SetUp() => SeTestSetup.Initialize();

    [Test]
    public void MomentsMatchThePositionsInATropicalChart()
    {
        var moments = PreNatalOrchestrator.Calculate(NatalJd, ConceptionJd,
            [Factors.Sun, Factors.ApogeeDuval], [Aspects.Conjunction, Aspects.Square],
            useAspects: true, useEclipses: false, useIngresses: true, useRetroDirect: true, LunarNodeTypes.MeanNode);

        Assert.That(moments.Any(m => m.Kind is IngressKind { Factor: Factors.ApogeeDuval }), Is.True);
        Assert.That(moments.Any(m => m.Kind is DirectKind or RetrogradeKind), Is.True);
        Assert.That(moments.Any(m => m.Kind is AspectKind), Is.True);

        foreach (var moment in moments)
        {
            var chart = AstronCalcOrchestrator.PerformCalculation(new CalcRequest(moment.PrenatalJD,
                new List<Factors> { Factors.Sun, Factors.ApogeeDuval }, HouseSystems.Placidus.SeId(), 258, 52.0, 7.0, 0.0, Config));
            MainAstronomicalPosition Position(Factors factor) => chart.Coordinates[factor].Ecliptical[0];
            void AssertSame(double actual, Factors factor) =>
                Assert.That(SeTestSetup.AngularDifference(actual, Position(factor).MainPos), Is.LessThan(0.001), $"{moment.Kind}");

            switch (moment.Kind)
            {
                case IngressKind ingress:
                    AssertSame(moment.Longitude1, ingress.Factor);
                    break;
                case DirectKind or RetrogradeKind:
                    AssertSame(moment.Longitude1, Factors.ApogeeDuval);
                    Assert.That(Math.Abs(Position(Factors.ApogeeDuval).MainPosSpeed), Is.LessThan(0.001));
                    break;
                case AspectKind aspect:
                    AssertSame(moment.Longitude1, aspect.Factor1);
                    AssertSame(moment.Longitude2!.Value, aspect.Factor2);
                    break;
                default:
                    Assert.Fail($"Unexpected moment {moment.Kind}");
                    break;
            }
        }
    }
}
