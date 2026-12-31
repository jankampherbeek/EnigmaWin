// SynastryOrbTextTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Progressive;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Aspects;
using EnigmaWin.Sources.Features.Synastry.UI;
using Aspect = EnigmaWin.Sources.Domain.Aspects;

namespace EnigmaWintest.Features.Synastry;

/// <summary>Orbs in the synastry lists are shown in degrees, minutes and seconds, truncated to whole seconds.</summary>
[TestFixture]
public class SynastryOrbTextTests
{
    private const double Orb = 1.0 + 2.0 / 60.0 + 3.9 / 3600.0;

    [Test]
    public void AspectRows_ShowSeconds()
    {
        var rows = SynastryAspectComparisonViewModel.BuildRows(
            [new FoundAspect(Factors.Sun, Factors.Moon, Aspect.Trine, Orb, 5.0)]);
        Assert.That(rows[0].OrbText, Is.EqualTo("1\u00b002'03\""));
    }

    [Test]
    public void DeclinationRows_ShowSeconds()
    {
        var rows = SynastryDeclinationComparisonViewModel.BuildRows(
            [new FoundParallel(Factors.Sun, Factors.Moon, false, Orb, 2.0)]);
        Assert.That(rows[0].OrbText, Is.EqualTo("1\u00b002'03\""));
    }
}
