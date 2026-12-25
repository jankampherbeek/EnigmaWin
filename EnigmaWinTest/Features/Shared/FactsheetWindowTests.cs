// FactsheetWindowTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.IO;
using EnigmaWin.Sources.Features.Shared.UI;

namespace EnigmaWinTest.Features.Shared;

[TestFixture]
public class FactsheetWindowTests
{
    [TestCase("waves", "nl", "waves-nl.pdf")]
    [TestCase("waves", "en", "waves-en.pdf")]
    [TestCase("waves", "de", "waves-ge.pdf")]
    [TestCase("waves", "fr", "waves-fr.pdf")]
    [TestCase("waves", "xx", "waves-en.pdf")]
    [TestCase("eclipses", "nl", "eclipses_nl.pdf")]
    [TestCase("eclipses", "en", "eclipses_en.pdf")]
    [TestCase("eclipses", "de", "eclipses_ge.pdf")]
    [TestCase("eclipses", "fr", "eclipses_fr.pdf")]
    [TestCase("eclipses", "xx", "eclipses_en.pdf")]
    [TestCase("combine", "de", "combine_ge.pdf")]
    [TestCase("secondary", "de", "secondary_ge.pdf")]
    public void PdfPath_GivesAnExistingFileForTheLanguage(string baseName, string language, string expected)
    {
        var path = FactsheetWindow.PdfPath(baseName, language);
        Assert.That(Path.GetFileName(path), Is.EqualTo(expected));
        Assert.That(File.Exists(path), Is.True, path);
    }
}
