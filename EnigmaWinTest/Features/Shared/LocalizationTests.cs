// LocalizationTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.ImportExport;
using EnigmaWin.Sources.Features.Research.Pipeline;
using EnigmaWin.Sources.Features.Research.UI;
using EnigmaWin.Sources.Features.Shared.Conversion;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWin.Sources.Features.Shared.UI;

namespace EnigmaWintest.Features.Shared;

/// <summary>All texts for the user exist in all four languages.</summary>
[TestFixture]
public class LocalizationTests
{
    private const string NotFound = "-- Text not found --";
    private static readonly string[] Languages = ["nl", "en", "de", "fr"];

    private static Dictionary<string, string> Texts(RbFile file, string language) =>
        File.ReadLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "i18n", language, $"{file}.strings"))
            .Select(line => Regex.Match(line, "^\\s*\"([^\"]+)\"\\s*=\\s*\"(.*)\"\\s*;"))
            .Where(match => match.Success)
            .ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value);

    private static List<string> Placeholders(string text) =>
        Regex.Matches(text, "\\{\\d[^}]*\\}").Select(match => match.Value).Order().ToList();

    private static Rosetta InLanguage(string language)
    {
        var rosetta = new Rosetta();
        rosetta.SetLanguage(language);
        return rosetta;
    }

    [TearDown]
    public void RestoreDecimalFormat() => DecimalFormat.Language = "en";

    [Test]
    public void AllLanguagesHaveTheSameKeysAndPlaceholders([Values] RbFile file)
    {
        var dutch = Texts(file, "nl");
        Assert.That(dutch, Is.Not.Empty);
        foreach (var language in Languages.Skip(1))
        {
            var other = Texts(file, language);
            Assert.That(other.Keys, Is.EquivalentTo(dutch.Keys), language);
            foreach (var (key, text) in dutch)
                Assert.That(Placeholders(other[key]), Is.EqualTo(Placeholders(text)), $"{language} {key}");
        }
    }

    [TestCaseSource(nameof(Languages))]
    public void EnumsHaveATranslation(string language)
    {
        var texts = Texts(RbFile.Localizable, language);
        Assert.Multiple(() =>
        {
            foreach (var factor in Enum.GetValues<Factors>()) Assert.That(texts.Keys, Does.Contain(factor.LocalizedName()));
            foreach (var aspect in Enum.GetValues<Aspects>()) Assert.That(texts.Keys, Does.Contain(aspect.LocalizedName()));
        });
    }

    [Test]
    public void FileFilter_DescribesEachFileTypeInTheLanguageOfTheUser()
    {
        Assert.That(FileDialogTexts.Filter(InLanguage("nl"), "png", "pdf"),
            Is.EqualTo("PNG-afbeelding (*.png)|*.png|PDF-document (*.pdf)|*.pdf"));
        Assert.That(FileDialogTexts.Filter(InLanguage("fr"), "csv", "*"),
            Is.EqualTo("Fichier CSV (*.csv)|*.csv|Tous les fichiers (*.*)|*.*"));
    }

    [TestCase("en", "1953 CE 01-29 08:37:30 (UT+01:00 DST) Greg.", "1953 CE 01-29 08:37:30 (UT+01:00 DST) Greg.")]
    [TestCase("fr", "something else", "something else")]
    public void StoredDate_KeepsItsForm(string language, string stored, string expected) =>
        Assert.That(StoredDateText.Localized(stored, InLanguage(language)), Is.EqualTo(expected));

    [Test]
    public void StoredDate_IsShownInTheLanguageOfTheUser()
    {
        var dutch = Texts(RbFile.Localizable, "nl");
        Assert.That(StoredDateText.Localized("44 BCE 03-15 12:00:00 (UT+00:00 DST) Jul.", InLanguage("nl")), Is.EqualTo(
            $"44 {dutch["enum.yearcount.bce"]} 03-15 12:00:00 (UT+00:00 {dutch["enum.dstoption.dst"]}) Jul."));
    }

    [TestCaseSource(nameof(Languages))]
    public void ImportErrors_HaveATextWithTheirValues(string language)
    {
        var rosetta = InLanguage(language);
        Assert.Multiple(() =>
        {
            foreach (var field in (string[])["month", "day", "hour", "minute", "second", "latitude", "longitude", "offset", "timezone", "zone+dst"])
            {
                var text = ImportErrorText.Describe(DataImportException.OutOfRange(12, field, "99"), rosetta);
                Assert.That(text, Does.Contain("12").And.Contain("99").And.Not.Contain(NotFound), field);
            }
            Assert.That(ImportErrorText.Describe(DataImportException.ParseError(3, "abc"), rosetta), Does.Contain("3").And.Contain("abc"));
            Assert.That(ImportErrorText.Describe(DataImportException.Unreadable("x.csv"), rosetta), Does.Contain("x.csv"));
            Assert.That(ImportErrorText.Describe(DataImportException.NoData(), rosetta), Is.Not.EqualTo(NotFound));
            Assert.That(ImportErrorText.Describe(new ImportException(ImportFailure.Database, "log", new IOException("cause")), rosetta),
                Does.Contain("cause").And.Not.Contain("log"));
        });
    }

    [TestCaseSource(nameof(Languages))]
    public void FieldsInExchangeMessages_HaveAName(string language)
    {
        var rosetta = InLanguage(language);
        foreach (var field in (string[])["day", "year", "name", "place", "country", "firstName", "lastName"])
            Assert.That(rosetta.GetText(RbFile.ImportExport, ImportExportKeys.Field(field)), Is.Not.EqualTo(NotFound), field);
    }
}
