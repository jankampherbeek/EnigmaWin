// GeoCoordinateConversionTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.Features.ImportExport.Shared;
using EnigmaWin.Sources.Features.Shared.Conversion;

namespace EnigmaWintest.Features.ImportExport;

/// <summary>Geographic coordinates are rounded to the nearest second; astronomical positions are truncated.</summary>
[TestFixture]
public class GeoCoordinateConversionTests
{
    [TestCase(52.21833, 52, 13, 6, true)]   // 5.988 seconds
    [TestCase(6.89555, 6, 53, 44, true)]    // 43.98 seconds
    [TestCase(-0.12574, 0, 7, 33, false)]   // 32.664 seconds
    [TestCase(10.0001, 10, 0, 0, true)]     // 0.36 seconds
    [TestCase(51.99999, 52, 0, 0, true)]    // 51:59:59.964
    public void ComponentsAreRounded(double value, int degrees, int minutes, int seconds, bool positive) =>
        Assert.That(GeoCoordinateConversion.Components(value), Is.EqualTo((degrees, minutes, seconds, positive)));

    [Test]
    public void EveryMinuteAndSecondSurvivesTheRoundTrip()
    {
        var differences = 0;
        for (var minutes = 0; minutes < 60; minutes++)
            for (var seconds = 0; seconds < 60; seconds++)
            {
                var value = GeoCoordinateConversion.DecimalDegrees(52, minutes, seconds, false);
                if (GeoCoordinateConversion.Components(value) != (52, minutes, seconds, false)) differences++;
            }
        Assert.That(differences, Is.Zero);
    }

    [Test]
    public void TextHasNoSignAndAstronomicalPositionIsStillTruncated()
    {
        Assert.That(GeoCoordinateConversion.DmsText(-52.21833), Is.EqualTo("52°13'06\""));
        Assert.That(PositionInDegreesConversion.DoubleToDms(52.21833), Is.EqualTo("52°13'05\""));
    }
}
