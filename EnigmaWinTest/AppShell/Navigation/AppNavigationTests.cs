// AppNavigationTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Linq;
using EnigmaWin.Sources.AppShell.Navigation;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis;

namespace EnigmaWintest.AppShell.Navigation;

[TestFixture]
public class AppNavigationTests
{
    [Test]
    public void EverySectionBelongsToExactlyOneMode()
    {
        foreach (var section in Enum.GetValues<NavSection>())
        {
            var modes = Enum.GetValues<AppMode>().Where(m => AppNavigation.SectionsFor(m).Contains(section)).ToList();
            Assert.That(modes, Has.Count.EqualTo(1), section.ToString());
            Assert.That(AppNavigation.ModeOf(section), Is.EqualTo(modes[0]));
        }
    }

    [Test]
    public void EveryModeAndSectionHasLabelKey()
    {
        foreach (var mode in Enum.GetValues<AppMode>())
            Assert.That(AppNavigation.RbKey(mode), Is.Not.Empty, mode.ToString());
        foreach (var section in Enum.GetValues<NavSection>())
            Assert.That(AppNavigation.RbKey(section), Is.Not.Empty, section.ToString());
    }

    [Test]
    public void ModesWithoutSectionsAreConfigAndSynastry()
    {
        var withoutSections = Enum.GetValues<AppMode>().Where(m => AppNavigation.SectionsFor(m).Count == 0);
        Assert.That(withoutSections, Is.EquivalentTo(new[] { AppMode.Config, AppMode.Synastry }));
    }

    [Test]
    public void EveryAnalysisItemIsInExactlyOneGroup()
    {
        foreach (var item in Enum.GetValues<AnalysisItem>())
        {
            var groups = AnalysisCatalog.Groups.Count(g => AnalysisCatalog.ItemsOf(g).Contains(item));
            Assert.That(groups, Is.EqualTo(1), item.ToString());
        }
    }

    [Test]
    public void EveryAnalysisItemHasOwnResultRoute()
    {
        var detailRoutes = Enum.GetValues<AnalysisItem>().Select(i => AnalysisCatalog.RoutesOf(i).Detail).ToList();
        Assert.That(detailRoutes, Is.Unique);
        Assert.That(detailRoutes, Has.None.EqualTo(AppRoutes.None));
        Assert.That(detailRoutes.All(AnalysisCatalog.IsAnalysisDetailRoute), Is.True);
    }

    [Test]
    public void NonAnalysisRoutesAreNotAnalysisDetailRoutes()
    {
        Assert.That(AnalysisCatalog.IsAnalysisDetailRoute(AppRoutes.RadixChart), Is.False);
        Assert.That(AnalysisCatalog.IsAnalysisDetailRoute(AppRoutes.RadixPositions), Is.False);
    }
}
