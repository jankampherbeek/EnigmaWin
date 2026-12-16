// RadixSearchModelTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Features.Radix.RadixSearch.UI;
using NUnit.Framework;

namespace EnigmaWinTest.Features.Radix.RadixSearch;

[TestFixture]
public class RadixSearchModelTests
{
    [TestCase("+02:00:00", 2.0)]
    [TestCase("+01:00", 1.0)]
    [TestCase("-05:30", -5.5)]
    [TestCase("-00:30:00", -0.5)]
    [TestCase("UTC", 0.0)]
    [TestCase("", 0.0)]
    [TestCase(null, 0.0)]
    public void ParseTimeZoneOffset_ReadsTheOffsetInHours(string? identifier, double expected)
    {
        Assert.That(RadixSearchModel.ParseTimeZoneOffset(identifier), Is.EqualTo(expected).Within(1e-9));
    }

    [TestCase("1582-10-04 12:00:00 +00:00:00 Jul.", false)]
    [TestCase("2026-07-15 14:00:00 +01:00:00 DST Greg.", true)]
    [TestCase("2026-07-15 14:00:00 +02:00:00", true)]
    [TestCase("AAF 4.10.1582j 12:00:00 (type *, timeType 0)", false)]
    [TestCase("AAF 15.7.2026g 14:00:00 (type *, timeType 0)", true)]
    [TestCase(null, true)]
    public void IsGregorian_ReadsTheCalendarFromTheOriginalInput(string? originalInput, bool expected)
    {
        Assert.That(RadixSearchModel.IsGregorian(originalInput), Is.EqualTo(expected));
    }
}
