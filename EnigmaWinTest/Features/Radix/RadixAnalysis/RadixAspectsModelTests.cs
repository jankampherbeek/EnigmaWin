// RadixAspectsModelTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Linq;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Aspects;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Aspects.UI;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using Aspect = EnigmaWin.Sources.Domain.Aspects;

namespace EnigmaWintest.Features.Radix.RadixAnalysis;

/// <summary>Tests for the rows in the list with aspects.</summary>
[TestFixture]
public class RadixAspectsModelTests
{
    [Test]
    public void BuildRows_SortsByExactness_NotByTheSizeOfTheOrb()
    {
        var rows = new RadixAspectsModel().BuildRows(
        [
            Found(Aspect.Sextile, 1.0, 2.0), Found(Aspect.Trine, 2.0, 10.0),
            Found(Aspect.Square, 0.0, 0.0), Found(Aspect.Conjunction, 0.01, 10.0)
        ], new Rosetta());

        Assert.That(rows.Select(row => row.ExactnessText), Is.EqualTo(new[] { "100%", "99%", "80%", "50%" }));
        Assert.That(rows.Select(row => row.OrbText.Split('\u00b0')[0]), Is.EqualTo(new[] { "0", "0", "2", "1" }));
        Assert.That(rows.Select(row => row.IsEvenRow), Is.EqualTo(new[] { true, false, true, false }));
    }

    private static FoundAspect Found(Aspect aspect, double orb, double maxOrb) =>
        new(Factors.Sun, Factors.Moon, aspect, orb, maxOrb);
}
