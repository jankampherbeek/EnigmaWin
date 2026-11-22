// ProgressiveCalendarSecondaryCuspsTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Collections.Generic;
using System.Linq;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Progressive;
using EnigmaWin.Sources.Features.Progressive.ProgressiveCalendar;
using EnigmaWintest.TestSupport;

namespace EnigmaWintest.Features.Progressive;

/// <summary>Secondary Ascendant and MC (secondary cusps) in the Progressive Calendar.</summary>
[TestFixture]
[Category(SeTestSetup.Integration)]
public class ProgressiveCalendarSecondaryCuspsTests
{
    private const double NatalJd = 2455197.5;
    private const double GeoLat  = 52.21805555555556;
    private const double GeoLon  = 6.895555555555555;
    private static readonly int Placidus = HouseSystems.Placidus.SeId();
    private static readonly List<Factors> RadixFactors =
        [Factors.Sun, Factors.Moon, Factors.Mercury, Factors.Venus, Factors.Mars];

    private static readonly CalculationConfig Config =
        CalculationConfig.Default with { HouseSystem = HouseSystems.Placidus, Ayanamsha = Ayanamshas.Tropical };

    [SetUp]
    public void SetUp() => SeTestSetup.Initialize();

    private static FullChart Radix()
    {
        var request = new CalcRequest(NatalJd, RadixFactors, Placidus, 258, GeoLat, GeoLon, 0.0, Config);
        return AstronCalcOrchestrator.PerformCalculation(request);
    }

    private static ProgressiveCalendarEventKindToggles OnlyCuspConjunctions() => new()
    {
        AspectsToRadix = false,
        ParallelsToRadix = false,
        AspectsProgToProg = false,
        ParallelsProgToProg = false,
        CuspConjunctions = true,
        RetrogradeDirectStations = false,
        OobEnterExit = false,
        DeclinationExtremes = false
    };

    private static ProgressiveCalendarResult Run(FullChart radix, SecondaryCuspMethods cuspMethod,
        double startJd, double endJd, ProgressiveCalendarEventKindToggles toggles, IReadOnlyList<Factors>? radixFactors = null)
    {
        var orchestrator = new ProgressiveCalendarOrchestrator(NatalJd, radix, LunarNodeTypes.MeanNode,
            new ProgressiveCalendarRadixLocation(GeoLat, GeoLon, Config));
        return orchestrator.FindEvents(startJd, endJd,
            [new ProgressiveCalendarSelection(ProgressiveCalendarTechnique.SecondaryDirection, [Factors.Sun],
                CuspMethod: cuspMethod)],
            radixFactors ?? [], [Aspects.Conjunction, Aspects.Square], 1.0, 1.0, 1.0, toggles);
    }

    private static List<CuspConjunctionKind> AngleConjunctions(ProgressiveCalendarResult result) =>
        result.Events.Select(e => e.Kind).OfType<CuspConjunctionKind>()
            .Where(k => k.Factor is Factors.Ascendant or Factors.Mc).ToList();

    [Test]
    public void NoCuspsGivesNoEventsForTheSecondaryAngles()
    {
        var result = Run(Radix(), SecondaryCuspMethods.None, NatalJd + 1.0,
            NatalJd + 90.0 * ProgressiveConstants.TropicalYear, OnlyCuspConjunctions());
        Assert.That(AngleConjunctions(result), Is.Empty);
    }

    [Test]
    public void NaibodMcReachesTheRadixCuspsAtTheirLongitude()
    {
        var radix = Radix();
        var result = Run(radix, SecondaryCuspMethods.Naibod, NatalJd + 1.0,
            NatalJd + 90.0 * ProgressiveConstants.TropicalYear, OnlyCuspConjunctions());
        var mcEvents = result.Events.Where(e => e.Kind is CuspConjunctionKind { Factor: Factors.Mc }).ToList();

        // In 90 years the MC moves about 89 degrees: it crosses at least two radix house cusps.
        Assert.That(mcEvents, Has.Count.GreaterThanOrEqualTo(2));
        Assert.Multiple(() =>
        {
            foreach (var e in mcEvents)
            {
                if (e.Kind is not CuspConjunctionKind { Cusp: HouseCuspTarget house }) continue;
                var cusp = radix.HousePositions.Cusps[house.Number - 1].Longitude;
                Assert.That(SeTestSetup.AngularDifference(e.Longitude, cusp), Is.LessThan(0.01), $"cusp {house.Number}");
            }
        });
    }

    [Test]
    public void QuotidianMcReturnsToTheRadixMcAboutOnceAYear()
    {
        var result = Run(Radix(), SecondaryCuspMethods.Quotidian, NatalJd + 30.0,
            NatalJd + 30.0 + ProgressiveConstants.TropicalYear, OnlyCuspConjunctions());
        var returns = AngleConjunctions(result).Count(k => k is { Factor: Factors.Mc, Cusp: MidheavenCuspTarget });
        Assert.That(returns, Is.EqualTo(1));
    }

    [Test]
    public void NaibodAspectsWithTheRadixAreFoundAndAscMcPairIsSkipped()
    {
        var toggles = OnlyCuspConjunctions();
        toggles.CuspConjunctions = false;
        toggles.AspectsToRadix = true;
        toggles.AspectsProgToProg = true;
        var result = Run(Radix(), SecondaryCuspMethods.Naibod, NatalJd + 1.0,
            NatalJd + 90.0 * ProgressiveConstants.TropicalYear, toggles, RadixFactors);
        var angles = new HashSet<Factors> { Factors.Ascendant, Factors.Mc };
        Assert.Multiple(() =>
        {
            Assert.That(result.Episodes.Any(e => angles.Contains(e.Factor1) && e.Kind is AspectToRadixKind), Is.True);
            Assert.That(result.Episodes.Any(e => angles.Contains(e.Factor1) && angles.Contains(e.Factor2)), Is.False);
        });
    }

    [Test]
    public void QuotidianCuspsLimitTheRangeToOneYear()
    {
        var limit = ProgressiveCalendarRangeLimiter.MaxRangeInDays(
            [new ProgressiveCalendarSelection(ProgressiveCalendarTechnique.SecondaryDirection, [Factors.Sun],
                CuspMethod: SecondaryCuspMethods.Quotidian)]);
        Assert.That(limit, Is.EqualTo(ProgressiveConstants.TropicalYear).Within(1e-6));
    }

    [Test]
    public void NaibodCuspsDoNotRestrictTheRange()
    {
        var limit = ProgressiveCalendarRangeLimiter.MaxRangeInDays(
            [new ProgressiveCalendarSelection(ProgressiveCalendarTechnique.SecondaryDirection, [Factors.Sun],
                CuspMethod: SecondaryCuspMethods.Naibod)]);
        Assert.That(limit, Is.EqualTo(ProgressiveCalendarRangeLimiter.DefaultLimitInDays).Within(1e-6));
    }
}
