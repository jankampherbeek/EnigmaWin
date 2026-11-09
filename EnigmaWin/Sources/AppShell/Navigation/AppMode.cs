// AppMode.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Collections.Generic;
using System.Linq;

namespace EnigmaWin.Sources.AppShell.Navigation;

/// <summary>The work modes of the application. The order of the values defines the order in the sidebar,
/// identical to AppMode in the Apple version.</summary>
public enum AppMode
{
    Radix,
    Synastry,
    Progressive,
    Cycles,
    Research,
    Calculators,
    Config,
    ImportExport
}

/// <summary>The sub-items of the work modes, shown in the sidebar under the active mode and in the menu.</summary>
public enum NavSection
{
    RadixOverview,
    RadixPositions,
    RadixAnalysis,
    RadixSearch,

    ProgressiveEvents,
    ProgressivePrimary,
    ProgressiveSecondary,
    ProgressiveTransit,
    ProgressiveSymbolic,
    ProgressiveSolar,
    ProgressivePrenatal,
    ProgressiveLogTimeScale,
    ProgressiveAgePoint,
    ProgressiveCalendar,

    CyclesAstronomical,
    CyclesWaves,
    CyclesMonthlyEphemeris,
    CyclesLongTimeEphemeris,
    CyclesEclipses,

    ResearchProjects,

    CalculatorsJulianDay,
    CalculatorsObliquity,

    ImportExportEnigma,
    ImportExportQuickChart,
    ImportExportAaf
}

/// <summary>Single definition of the modes, their sub-items, labels and icons.
/// Used by both the menu and the sidebar, so both stay identical.</summary>
public static class AppNavigation
{
    private static readonly Dictionary<AppMode, NavSection[]> SectionsByMode = new()
    {
        [AppMode.Radix] =
        [
            NavSection.RadixOverview, NavSection.RadixPositions, NavSection.RadixAnalysis, NavSection.RadixSearch
        ],
        [AppMode.Synastry] = [],
        [AppMode.Progressive] =
        [
            NavSection.ProgressiveEvents, NavSection.ProgressivePrimary, NavSection.ProgressiveSecondary,
            NavSection.ProgressiveTransit, NavSection.ProgressiveSymbolic, NavSection.ProgressiveSolar,
            NavSection.ProgressivePrenatal, NavSection.ProgressiveLogTimeScale, NavSection.ProgressiveAgePoint,
            NavSection.ProgressiveCalendar
        ],
        [AppMode.Cycles] =
        [
            NavSection.CyclesAstronomical, NavSection.CyclesWaves, NavSection.CyclesMonthlyEphemeris,
            NavSection.CyclesLongTimeEphemeris, NavSection.CyclesEclipses
        ],
        [AppMode.Research]    = [NavSection.ResearchProjects],
        [AppMode.Calculators] = [NavSection.CalculatorsJulianDay, NavSection.CalculatorsObliquity],
        [AppMode.Config]      = [],
        [AppMode.ImportExport] =
        [
            NavSection.ImportExportEnigma, NavSection.ImportExportQuickChart, NavSection.ImportExportAaf
        ]
    };

    /// <summary>The sub-items of a mode, in display order. Empty for modes without sub-items.</summary>
    public static IReadOnlyList<NavSection> SectionsFor(AppMode mode) => SectionsByMode[mode];

    public static AppMode ModeOf(NavSection section) =>
        SectionsByMode.First(pair => pair.Value.Contains(section)).Key;

    /// <summary>The sub-item that is opened when a mode is activated for the first time.</summary>
    public static NavSection? DefaultSection(AppMode mode) =>
        SectionsByMode[mode].Length > 0 ? SectionsByMode[mode][0] : null;

    /// <summary>Key in Localizable.strings for the name of the mode.</summary>
    public static string RbKey(AppMode mode) => mode switch
    {
        AppMode.Radix        => "menu.radix",
        AppMode.Synastry     => "menu.synastry",
        AppMode.Progressive  => "menu.progressive",
        AppMode.Cycles       => "menu.periods",
        AppMode.Research     => "menu.research",
        AppMode.Calculators  => "menu.calculators",
        AppMode.Config       => "menu.config",
        AppMode.ImportExport => "menu.importexport",
        _                    => ""
    };

    /// <summary>Key in Localizable.strings for the name of the sub-item.</summary>
    public static string RbKey(NavSection section) => section switch
    {
        NavSection.RadixOverview           => "menu.radix.overview",
        NavSection.RadixPositions          => "menu.radix.positions",
        NavSection.RadixAnalysis           => "menu.radix.analysis",
        NavSection.RadixSearch             => "menu.radix.search",
        NavSection.ProgressiveEvents       => "menu.progressive.events",
        NavSection.ProgressivePrimary      => "menu.progressive.primdir",
        NavSection.ProgressiveSecondary    => "menu.progressive.secondary",
        NavSection.ProgressiveTransit      => "menu.progressive.transit",
        NavSection.ProgressiveSymbolic     => "menu.progressive.symbolic",
        NavSection.ProgressiveSolar        => "menu.progressive.solarreturn",
        NavSection.ProgressivePrenatal     => "menu.progressive.prenatal",
        NavSection.ProgressiveLogTimeScale => "menu.progressive.logtimescale",
        NavSection.ProgressiveAgePoint     => "menu.progressive.agepoint",
        NavSection.ProgressiveCalendar     => "menu.progressive.calendar",
        NavSection.CyclesAstronomical      => "menu.cycles.astronomical",
        NavSection.CyclesWaves             => "menu.cycles.waves",
        NavSection.CyclesMonthlyEphemeris  => "menu.cycles.monthlyephemeris",
        NavSection.CyclesLongTimeEphemeris => "menu.cycles.longtimeephemeris",
        NavSection.CyclesEclipses          => "menu.cycles.eclipses",
        NavSection.ResearchProjects        => "menu.research.projects",
        NavSection.CalculatorsJulianDay    => "menu.calculators.julianday",
        NavSection.CalculatorsObliquity    => "menu.calculators.obliquity",
        NavSection.ImportExportEnigma      => "menu.importexport.enigma",
        NavSection.ImportExportQuickChart  => "menu.importexport.quickchart",
        NavSection.ImportExportAaf         => "menu.importexport.aaf",
        _                                  => ""
    };

    /// <summary>Icon of the mode in the sidebar, a glyph from the Segoe MDL2 Assets font.</summary>
    public static string Glyph(AppMode mode) => mode switch
    {
        AppMode.Radix        => "",   // globe
        AppMode.Synastry     => "",   // people
        AppMode.Progressive  => "",   // forward
        AppMode.Cycles       => "",   // wave line
        AppMode.Research     => "",   // library
        AppMode.Calculators  => "",   // calculator
        AppMode.Config       => "",   // gear
        AppMode.ImportExport => "",   // arrows up/down
        _                    => ""
    };
}
