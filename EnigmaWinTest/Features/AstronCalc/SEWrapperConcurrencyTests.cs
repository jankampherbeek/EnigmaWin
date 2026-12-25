// SEWrapperConcurrencyTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWintest.TestSupport;

namespace EnigmaWinTest.Features.AstronCalc;

/// <summary>The Swiss Ephemeris keeps its state in global variables. Calculations on several threads at the same time
/// (e.g. a long time ephemeris in the background and a chart on the UI thread) must not disturb each other.</summary>
[TestFixture]
public class SEWrapperConcurrencyTests
{
    private const int SwissEphemeris = 2 + 256;
    private const int Moshier = 4 + 256;   // another ephemeris: the library releases the memory for all planets

    [SetUp]
    public void SetUp() => SeTestSetup.Initialize();

    [Test]
    public void SimultaneousCalculations_GiveTheSameResultsAsSeparateCalculations()
    {
        var expected = new[] { SwissEphemeris, Moshier, SwissEphemeris, Moshier }.Select(Positions).ToList();

        var actual = new[] { SwissEphemeris, Moshier, SwissEphemeris, Moshier }
            .Select(flags => Task.Run(() => Positions(flags))).ToList();
        Task.WaitAll(actual.ToArray<Task>());

        for (var i = 0; i < expected.Count; i++)
            Assert.That(actual[i].Result, Is.EqualTo(expected[i]).Within(1e-9));
    }

    private static double[] Positions(int flags) =>
        Enumerable.Range(0, 1000)
            .SelectMany(day => new[] { Factors.Sun, Factors.Moon, Factors.Mars, Factors.Pluto }
                .Select(f => SEWrapper.CalculateFactorPosition(2451545.0 + day * 40, f.SeId(), flags)!.MainPos))
            .ToArray();
}
