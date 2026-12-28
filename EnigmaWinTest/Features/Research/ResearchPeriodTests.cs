// ResearchPeriodTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.IO;
using System.Text.Json;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Research.Analysis;
using EnigmaWin.Sources.Features.Research.Pipeline;
using EnigmaWintest.TestSupport;
using Microsoft.Data.Sqlite;
using InquiriesEnum = EnigmaWin.Sources.Features.Research.Inquiries.Inquiries;

namespace EnigmaWinTest.Features.Research;

/// <summary>Research with charts outside the calculable period of a factor: that factor is not counted for these charts.</summary>
[TestFixture]
[Category(SeTestSetup.Integration)]
public class ResearchPeriodTests
{
    private static readonly List<Factors> Used = [Factors.Sun, Factors.Chiron];
    private string _folder = string.Empty;

    [SetUp]
    public void SetUp()
    {
        SeTestSetup.Initialize();
        _folder = Directory.CreateTempSubdirectory("EnigmaResearch").FullName;
        using var db = new ResearchDbManager(_folder);
        db.Insert(new ResearchInputRecord(1, true, 52.0, 7.0, 1950, 6, 1, 12, 0, 0, 0.0));
        db.Insert(new ResearchInputRecord(2, true, 52.0, 7.0, 100, 6, 1, 12, 0, 0, 0.0));
    }

    [TearDown]
    public void TearDown()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_folder, true);
    }

    private ResultsBinaryFile Calculate(ResearchConfig config)
    {
        new ResearchPipelineOrchestrator().RunAsync(_folder, config, new Progress<PipelineProgress>()).GetAwaiter().GetResult();
        var file = ResultsBinaryFile.OpenForReading(_folder);
        file.OpenMemoryMap();
        return file;
    }

    private static ResearchConfig Config(InquiriesEnum inquiry) => new()
    {
        EnabledFactorIds = Used.Select(f => (int)f).ToList(),
        InquiryId = (int)inquiry,
        HouseSystemId = (int)HouseSystems.Placidus,
        CalculationConfigJson = JsonSerializer.Serialize(CalculationConfig.Default)
    };

    [Test]
    public void FactorsInSigns_CountsOnlyCalculablePositions()
    {
        var config = Config(InquiriesEnum.FactorsInSigns);
        using var file = Calculate(config);
        var result = new FactorsInSignsWorker(file, config).Run();
        Assert.That(result.Distributions.Select(d => d.SignCounts.Sum(c => c.DataCount)), Is.EqualTo(new[] { 2, 1 }));
    }

    /// <summary>All selectable factors have the same positions as in a chart; none of them is left at 0 degrees.
    /// Zero Aries is not available in a sidereal zodiac.</summary>
    [TestCase(InquiriesEnum.FactorsInSigns, Ayanamshas.Tropical, ProjectionTypes.TwoDimensional)]
    [TestCase(InquiriesEnum.FactorsInSigns, Ayanamshas.Lahiri, ProjectionTypes.ObliqueLongitude)]
    [TestCase(InquiriesEnum.Parallels, Ayanamshas.Lahiri, ProjectionTypes.TwoDimensional)]
    public void AllFactors_HaveTheSamePositionsAsInAChart(InquiriesEnum inquiry, Ayanamshas ayanamsha, ProjectionTypes projection)
    {
        var calcConfig = CalculationConfig.Default with { Ayanamsha = ayanamsha, ProjectionType = projection };
        var factors = FactorsExtensions.SelectableFactors.Where(f => f != Factors.Earth).ToList();
        var config = new ResearchConfig
        {
            EnabledFactorIds = factors.Select(f => (int)f).ToList(),
            InquiryId = (int)inquiry,
            HouseSystemId = (int)HouseSystems.Placidus,
            CalculationConfigJson = JsonSerializer.Serialize(calcConfig)
        };
        using var file = Calculate(config);
        var data = file.ReadRecord(0).Data;
        var jd = SEWrapper.JulianDay(new AstronomicalDate(1950, 6, 1), new AstronomicalTime(12.0));
        var chart = AstronCalcOrchestrator.PerformCalculation(new CalcRequest(jd, factors, HouseSystems.Placidus.SeId(), 0,
            52.0, 7.0, 0.0, calcConfig with { ProjectionType = ProjectionTypes.TwoDimensional })).Coordinates;
        Factors[] longitudeOnly = [Factors.PersephoneCarteret, Factors.VulcanusCarteret, Factors.ApogeeDuval, Factors.PriapusDuval];
        Assert.Multiple(() =>
        {
            foreach (var layout in config.FactorLayouts)
            {
                if (!layout.Factor.IsMeaningful(ayanamsha))
                {
                    Assert.That(chart.ContainsKey(layout.Factor), Is.False);
                    Assert.That(ResultsBinaryFile.ReadPosition(data, layout.ByteOffset), Is.Null, layout.Factor.ToString());
                    continue;
                }
                var expected = config.UseEcliptical ? chart[layout.Factor].Ecliptical[0] : chart[layout.Factor].Equatorial[0];
                var (main, deviation) = (ResultsBinaryFile.ReadPosition(data, layout.ByteOffset), ResultsBinaryFile.ReadPosition(data, layout.ByteOffset + 8));
                if (config.UseEquatorial && longitudeOnly.Contains(layout.Factor))
                {
                    Assert.That(deviation, Is.Null, layout.Factor.ToString());
                    continue;
                }
                Assert.That(main, Is.EqualTo(expected.MainPos).Within(1e-4), layout.Factor.ToString());
                Assert.That(deviation, Is.EqualTo(expected.Deviation).Within(1e-4), layout.Factor.ToString());
            }
        });
    }

    [Test]
    public void OtherInquiries_IgnoreMissingPositions()
    {
        var config = Config(InquiriesEnum.Unaspect);
        using (var file = Calculate(config))
        {
            var result = new UnaspectWorker(file, config, [0.0], [1.0], new Dictionary<Factors, double>(), 0.0).Run();
            Assert.That(result.Counts.Select(c => c.DataCount), Is.EqualTo(new[] { 2, 1 }));
        }

        config = Config(InquiriesEnum.Parallels);
        using (var file = Calculate(config))
        {
            var result = new ParallelsWorker(file, config, 200.0).Run();
            Assert.That(result.Counts.Select(c => c.DataCount), Is.EqualTo(new[] { 1, 1 }));
        }
    }
}
