// SynastryResultScreensTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.Input;
using EnigmaWin.Sources.AppShell.Navigation;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Progressive;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Midpoints;
using EnigmaWin.Sources.Features.Shared.Glyphs;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWin.Sources.Features.Synastry;
using EnigmaWin.Sources.Features.Synastry.UI;

namespace EnigmaWintest.Features.Synastry;

/// <summary>Row order of the declination and midpoint comparison, and the close command of the result screens.</summary>
[TestFixture]
public class SynastryResultScreensTests
{
    private static readonly IRosetta Rosetta = new KeyRosetta();

    private static string[] Glyphs(params Factors[] factors) =>
        factors.Select(GlyphSelector.GetGlyphForFactor).ToArray();

    [Test]
    public void DeclinationRows_UseStandardOrderOfFactors()
    {
        var rows = SynastryDeclinationComparisonViewModel.BuildRows(
        [
            new FoundParallel(Factors.Moon, Factors.Pluto, false, 0.1, 1.0),
            new FoundParallel(Factors.Moon, Factors.Venus, true,  0.2, 1.0),
            new FoundParallel(Factors.Sun,  Factors.Mars,  false, 0.3, 1.0)
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(rows.Select(r => r.RadixGlyph), Is.EqualTo(Glyphs(Factors.Sun, Factors.Moon, Factors.Moon)));
            Assert.That(rows.Select(r => r.PartnerGlyph), Is.EqualTo(Glyphs(Factors.Mars, Factors.Venus, Factors.Pluto)));
        });
    }

    [Test]
    public void MidpointRows_UseStandardOrderOfFactors()
    {
        var rows = SynastryMidpointComparisonViewModel.BuildRows(
        [
            new MidpointMatch(Factors.Moon, Factors.Mars,  10.0, Factors.Sun,   10.0, 0.1, 1.0),
            new MidpointMatch(Factors.Mars, Factors.Sun,   20.0, Factors.Pluto, 20.0, 0.2, 1.0),
            new MidpointMatch(Factors.Sun,  Factors.Mars,  20.0, Factors.Venus, 20.0, 0.3, 1.0),
            new MidpointMatch(Factors.Sun,  Factors.Moon,  30.0, Factors.Pluto, 30.0, 0.4, 1.0)
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(rows.Select(r => r.Glyph1), Is.EqualTo(Glyphs(Factors.Sun, Factors.Sun, Factors.Sun, Factors.Moon)));
            Assert.That(rows.Select(r => r.Glyph2), Is.EqualTo(Glyphs(Factors.Moon, Factors.Mars, Factors.Mars, Factors.Mars)));
            Assert.That(rows.Select(r => r.RadixGlyph), Is.EqualTo(Glyphs(Factors.Pluto, Factors.Venus, Factors.Pluto, Factors.Sun)));
        });
    }

    /// <summary>Under the name of a chart: midpoints of the other chart, occupied by the chart's own factors.</summary>
    [Test]
    public void MidpointMatches_AreFormedByOtherChartAndOccupiedByOwnFactors()
    {
        var model = new SynastryModel();
        // Midpoint Sun/Moon of B is 20 degrees, where the Sun of A is. The midpoint of A (110) is not occupied by B.
        model.Add(Chart("A", sun: 20.0, moon: 200.5));
        model.Add(Chart("B", sun: 10.0, moon: 30.0));

        var viewModel = new SynastryMidpointComparisonViewModel(
            Rosetta, model, new ConfigContext(), new NavigationService(new UnsavedChangesGuard(() => UnsavedChangesChoice.Cancel)));

        Assert.Multiple(() =>
        {
            Assert.That(viewModel.ChartAName, Is.EqualTo("A"));
            Assert.That(viewModel.MatchesA.Any(m => m is { Factor1: Factors.Sun, Factor2: Factors.Moon, MatchingFactor: Factors.Sun }
                && Math.Abs(m.MatchingPosition - 20.0) < 1e-8 && Math.Abs(m.MidpointPosition - 20.0) < 1e-8), Is.True);
            Assert.That(viewModel.MatchesB.Any(m => Math.Abs(m.MidpointPosition - 20.0) < 1e-8), Is.False);
        });
    }

    private static NamedChart Chart(string name, double sun, double moon)
    {
        var cusp   = new FullCuspPosition(250.0, 0.0, 0.0, new HorizontalPosition(0.0, 0.0));
        var houses = new HousePositions([], cusp, cusp, cusp, cusp);
        var coordinates = new Dictionary<Factors, FullFactorPosition>
        {
            [Factors.Sun]  = Position(sun),
            [Factors.Moon] = Position(moon)
        };
        return new NamedChart(Guid.NewGuid(), name, new FullChart(coordinates, houses, 0, 0, 23.5), 0.0, 0.0, 0.0);
    }

    private static FullFactorPosition Position(double longitude) =>
        new([new MainAstronomicalPosition(longitude, 0.0, 1.0)], [], []);

    [TestCase(AppRoutes.SynastryCompare)]
    [TestCase(AppRoutes.SynastryComposite)]
    [TestCase(AppRoutes.SynastryCombine)]
    [TestCase(AppRoutes.SynastryMidpointComparison)]
    [TestCase(AppRoutes.SynastryDeclinationComparison)]
    public void CloseCommand_EmptiesDetailPane(string route)
    {
        var navigation = new NavigationService(new UnsavedChangesGuard(() => UnsavedChangesChoice.Cancel));
        navigation.NavigateDetail(route);

        CloseCommandFor(route, navigation).Execute(null);

        Assert.That(navigation.CurrentDetailRoute, Is.EqualTo(AppRoutes.None));
    }

    private static IRelayCommand CloseCommandFor(string route, INavigationService navigation)
    {
        var model  = new SynastryModel();
        var config = new ConfigContext();
        return route switch
        {
            AppRoutes.SynastryCompare => new SynastryCompareViewModel(Rosetta, model, config, navigation).CloseCommand,
            AppRoutes.SynastryComposite => new SynastryCompositeViewModel(Rosetta, model, config,
                new SynastryDerivedChartViewModel(Rosetta, config), navigation).CloseCommand,
            AppRoutes.SynastryCombine => new SynastryCombineViewModel(Rosetta, model, config,
                new SynastryDerivedChartViewModel(Rosetta, config), navigation).CloseCommand,
            AppRoutes.SynastryMidpointComparison => new SynastryMidpointComparisonViewModel(Rosetta, model, config, navigation).CloseCommand,
            AppRoutes.SynastryDeclinationComparison => new SynastryDeclinationComparisonViewModel(Rosetta, model, config, navigation).CloseCommand,
            _ => throw new ArgumentOutOfRangeException(nameof(route))
        };
    }

    private sealed class KeyRosetta : IRosetta
    {
        public void SetLanguage(string language) { }
        public string GetLanguage() => "en";
        public string GetText(RbFile file, string key) => key;
    }
}
