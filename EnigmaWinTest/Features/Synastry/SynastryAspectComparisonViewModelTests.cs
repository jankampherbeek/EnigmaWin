// SynastryAspectComparisonViewModelTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Linq;
using EnigmaWin.Sources.AppShell.Navigation;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Aspects;
using EnigmaWin.Sources.Features.Shared.Glyphs;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWin.Sources.Features.Synastry;
using EnigmaWin.Sources.Features.Synastry.UI;

namespace EnigmaWintest.Features.Synastry;

/// <summary>Tests for the row order and the close command of the aspect comparison.</summary>
[TestFixture]
public class SynastryAspectComparisonViewModelTests
{
    [Test]
    public void BuildRows_UsesStandardOrderOfFactors()
    {
        FoundAspect[] aspects =
        [
            new(Factors.Mc,   Factors.Sun,   Aspects.Conjunction, 0.1, 5.0),
            new(Factors.Moon, Factors.Pluto, Aspects.Conjunction, 0.2, 5.0),
            new(Factors.Sun,  Factors.Mars,  Aspects.Conjunction, 0.3, 5.0),
            new(Factors.Moon, Factors.Venus, Aspects.Conjunction, 0.4, 5.0)
        ];

        var rows = SynastryAspectComparisonViewModel.BuildRows(aspects);

        Factors[] expectedOwn   = [Factors.Sun, Factors.Moon, Factors.Moon, Factors.Mc];
        Factors[] expectedOther = [Factors.Mars, Factors.Venus, Factors.Pluto, Factors.Sun];
        Assert.Multiple(() =>
        {
            Assert.That(rows.Select(r => r.RadixGlyph), Is.EqualTo(expectedOwn.Select(GlyphSelector.GetGlyphForFactor)));
            Assert.That(rows.Select(r => r.PartnerGlyph), Is.EqualTo(expectedOther.Select(GlyphSelector.GetGlyphForFactor)));
            Assert.That(rows.Select(r => r.IsOddRow), Is.EqualTo(new[] { false, true, false, true }));
        });
    }

    [Test]
    public void CloseCommand_EmptiesDetailPane()
    {
        var navigation = new NavigationService(new UnsavedChangesGuard(() => UnsavedChangesChoice.Cancel));
        navigation.NavigateDetail(AppRoutes.SynastryAspectComparison);
        var viewModel = new SynastryAspectComparisonViewModel(
            new KeyRosetta(), new SynastryModel(), new ConfigContext(), navigation);

        viewModel.CloseCommand.Execute(null);

        Assert.That(navigation.CurrentDetailRoute, Is.EqualTo(AppRoutes.None));
    }

    private sealed class KeyRosetta : IRosetta
    {
        public void SetLanguage(string language) { }
        public string GetLanguage() => "en";
        public string GetText(RbFile file, string key) => key;
    }
}
