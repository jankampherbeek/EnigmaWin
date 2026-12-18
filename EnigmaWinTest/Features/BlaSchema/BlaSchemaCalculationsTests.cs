// BlaSchemaCalculationsTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Collections.Generic;
using System.Linq;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.BlaSchema;

namespace EnigmaWintest.Features.BlaSchema;

/// <summary>Port of EnigmaApl's BlaSchemaCalculationsTests (golden fixture from Enigma.Test IntegrationTestBlaSchema),
/// so both apps check the BLA schema calculations against the same values.</summary>
[TestFixture]
public class BlaSchemaCalculationsTests
{
    private static BlaChartLongitudes MakeChart()
    {
        var points = new Dictionary<Factors, double>
        {
            [Factors.Sun] = 136.6, [Factors.Moon] = 308.75, [Factors.Mercury] = 124.6, [Factors.Venus] = 99.95,
            [Factors.Mars] = 181.09, [Factors.Jupiter] = 103.3, [Factors.Saturn] = 1.35, [Factors.Uranus] = 61.12,
            [Factors.Neptune] = 1.85, [Factors.Pluto] = 302.25, [Factors.PersephoneCarteret] = 337.6,
            [Factors.VulcanusCarteret] = 84.75, [Factors.ApogeeMean] = 225.0, [Factors.ApogeeKoch] = 224.1,
            [Factors.Priapus] = 45.0, [Factors.PriapusKoch] = 44.1, [Factors.BlackSun] = 103.55, [Factors.Diamond] = 283.55,
            [Factors.NorthNode] = 338.6, [Factors.SouthNode] = 168.6, [Factors.Beast] = 259.85, [Factors.Dragon] = 79.85,
            [Factors.FortunaSect] = 88.85, [Factors.Ascendant] = 276.55, [Factors.Mc] = 222.65
        };
        var cusps = new Dictionary<int, double>
        {
            [1] = 276.55, [2] = 327.11, [3] = 13.52, [4] = 42.65, [5] = 62.7, [6] = 79.58,
            [7] = 96.55, [8] = 147.11, [9] = 193.52, [10] = 222.65, [11] = 242.7, [12] = 259.58
        };
        return new BlaChartLongitudes(points, cusps);
    }

    private static BlaSchemaOrchestrator MakeOrchestrator() =>
        new(MakeChart(), false, Factors.NorthNode, Factors.SouthNode, BlaApogeeCorrectionType.Koch);

    [Test]
    public void SignCountsMatchGoldenFixture()
    {
        var result = MakeOrchestrator().GetSignCounts();
        int[] expected = [2, 2, 4, 3, 2, 1, 1, 3, 1, 2, 2, 2];
        Assert.That(result, Has.Count.EqualTo(12));
        for (var sign = 1; sign <= 12; sign++)
        {
            Assert.That(result[sign], Is.EqualTo(expected[sign - 1]), $"sign {sign}");
        }
    }

    [Test]
    public void HouseCountsMatchGoldenFixture()
    {
        var result = MakeOrchestrator().GetHouseCounts();
        int[] expected = [3, 4, 0, 3, 0, 3, 5, 2, 0, 2, 0, 1];
        Assert.That(result, Has.Count.EqualTo(12));
        for (var house = 1; house <= 12; house++)
        {
            Assert.That(result[house], Is.EqualTo(expected[house - 1]), $"house {house}");
        }
    }

    [Test]
    public void CrossesAndElementsCoverSameTotal()
    {
        var (crosses, elements) = MakeOrchestrator().GetCrossElementCounts();
        Assert.That(crosses, Has.Count.EqualTo(3));
        Assert.That(elements, Has.Count.EqualTo(4));
        Assert.That(crosses.Values.Sum(l => l.Total), Is.EqualTo(elements.Values.Sum(l => l.Total)));
    }

    [Test]
    public void DispositorsCoverSixAxes()
    {
        Assert.That(MakeOrchestrator().GetDispositors(false), Has.Count.EqualTo(6));
    }

    [Test]
    public void PointDetailsFollowStandardSequence()
    {
        var points = MakeOrchestrator().GetPointDetails().Select(d => d.Point).ToList();
        var expected = BlaSchemaDomain.StandardSequence(BlaApogeeCorrectionType.Koch).Where(points.Contains).ToList();
        Assert.That(points, Is.EqualTo(expected));
    }

    [Test]
    public void RequestedFactorsMatchAplPointSet()
    {
        var factors = BlaSchemaDomain.BuildRequestedFactors(false, false, BlaApogeeCorrectionType.Duval);
        Assert.Multiple(() =>
        {
            Assert.That(factors, Does.Contain(Factors.FortunaSect));
            Assert.That(factors, Does.Not.Contain(Factors.FortunaNoSect));
            Assert.That(factors, Does.Contain(Factors.ApogeeDuval));
            Assert.That(factors, Does.Contain(Factors.PriapusDuval));
            Assert.That(factors, Does.Not.Contain(Factors.Ascendant));
            Assert.That(factors, Does.Not.Contain(Factors.Chiron));
        });
    }
}
