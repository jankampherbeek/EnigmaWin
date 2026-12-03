// DecimalFormatTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Features.Shared.Conversion;

namespace EnigmaWintest.Features.Shared.Conversion;

/// <summary>Tests for DecimalFormat: decimal separator per UI language.</summary>
[TestFixture]
[NonParallelizable]
public class DecimalFormatTests
{
    private string _savedLanguage = "en";

    [SetUp]
    public void SetUp() => _savedLanguage = DecimalFormat.Language;

    [TearDown]
    public void TearDown() => DecimalFormat.Language = _savedLanguage;

    [TestCase("nl", ",")]
    [TestCase("fr", ",")]
    [TestCase("en", ".")]
    [TestCase("de", ".")]
    public void TestSeparatorPerLanguage(string language, string expected)
    {
        Assert.That(DecimalFormat.SeparatorForLanguage(language), Is.EqualTo(expected));
    }

    [TestCase("nl", "12,3457")]
    [TestCase("fr", "12,3457")]
    [TestCase("en", "12.3457")]
    [TestCase("de", "12.3457")]
    public void TestFixedFollowsLanguage(string language, string expected)
    {
        DecimalFormat.Language = language;
        Assert.That(DecimalFormat.Fixed(12.34567, 4), Is.EqualTo(expected));
    }

    [Test]
    public void TestFixedNegativeAndZeroDecimals()
    {
        DecimalFormat.Language = "nl";
        Assert.That(DecimalFormat.Fixed(-0.5, 2), Is.EqualTo("-0,50"));
        Assert.That(DecimalFormat.Fixed(45.5, 0), Is.EqualTo("46"));
    }

    [Test]
    public void TestTrimmed()
    {
        DecimalFormat.Language = "fr";
        Assert.That(DecimalFormat.Trimmed(2.5, 4), Is.EqualTo("2,5"));
        Assert.That(DecimalFormat.Trimmed(3.0, 4), Is.EqualTo("3"));
        Assert.That(DecimalFormat.Trimmed(-0.00001, 2), Is.EqualTo("0"));
    }

    [Test]
    public void TestSignificant()
    {
        DecimalFormat.Language = "nl";
        Assert.That(DecimalFormat.Significant(22.5, 5), Is.EqualTo("22,5"));
        Assert.That(DecimalFormat.Significant(120.0, 5), Is.EqualTo("120"));
    }

    [TestCase("2.5", 2.5)]
    [TestCase("2,5", 2.5)]
    [TestCase(" 7 ", 7.0)]
    public void TestTryParseAcceptsPointAndComma(string text, double expected)
    {
        Assert.That(DecimalFormat.TryParse(text, out var value), Is.True);
        Assert.That(value, Is.EqualTo(expected));
    }

    [Test]
    public void TestTryParseRejectsInvalid()
    {
        Assert.That(DecimalFormat.TryParse("abc", out _), Is.False);
        Assert.That(DecimalFormat.TryParse("", out _), Is.False);
    }
}
