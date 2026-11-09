// SeTestSetup.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.IO;
using EnigmaWin.Sources.Features.AstronCalc;

namespace EnigmaWintest.TestSupport;

/// <summary>Shared helpers for tests that use the real Swiss Ephemeris.</summary>
public static class SeTestSetup
{
    /// <summary>Category for tests that combine several parts of the calculation (real Swiss Ephemeris).</summary>
    public const string Integration = "Integration";

    /// <summary>Category for the reference ("golden master") charts.</summary>
    public const string Reference = "Reference";

    /// <summary>Initializes the Swiss Ephemeris with the ephemeris files in the 'se' folder of the test output,
    /// the same files the app uses. Without that folder the Moshier fallback is used, which is less precise.</summary>
    public static void Initialize()
    {
        var sePath = Path.Combine(AppContext.BaseDirectory, "se");
        SEWrapper.SeInitializer(Directory.Exists(sePath) ? sePath : AppContext.BaseDirectory);
    }

    /// <summary>Smallest difference between two angles in degrees, so 359.9999 and 0.0001 are close.</summary>
    public static double AngularDifference(double a, double b)
    {
        var diff = Math.Abs(a - b) % 360.0;
        return Math.Min(diff, 360.0 - diff);
    }
}
