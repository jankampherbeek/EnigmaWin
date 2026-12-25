// EphemerisHelpTextsTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;

namespace EnigmaWinTest.Features.Periods;

/// <summary>The input and the results of the ephemerides each have their own help text.</summary>
[TestFixture]
public class EphemerisHelpTextsTests
{
    [Test]
    public void InputAndResultsHaveDifferentHelpTexts(
        [Values("nl", "en", "de", "fr")] string language,
        [Values(RbFile.MonthlyEphemeris, RbFile.LongTimeEphemeris)] RbFile file)
    {
        var rosetta = new Rosetta();
        rosetta.SetLanguage(language);
        var key = file == RbFile.MonthlyEphemeris ? "view.ephemeris.help" : "view.ltephemeris.help";
        var missing = rosetta.GetText(file, "no.such.key");

        var input = rosetta.GetText(file, key);
        var results = rosetta.GetText(file, key + ".results");

        Assert.That(input, Is.Not.EqualTo(missing).And.Contains("\n\n"));
        Assert.That(results, Is.Not.EqualTo(missing).And.Contains("\n\n"));
        Assert.That(results, Is.Not.EqualTo(input));
    }
}
