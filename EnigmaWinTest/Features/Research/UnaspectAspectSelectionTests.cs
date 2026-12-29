// UnaspectAspectSelectionTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.IO;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Research.Analysis;
using EnigmaWin.Sources.Features.Research.Pipeline;
using InquiriesEnum = EnigmaWin.Sources.Features.Research.Inquiries.Inquiries;

namespace EnigmaWinTest.Features.Research;

/// <summary>The inquiry Unaspected only checks the aspects that are in use in the configuration.</summary>
[TestFixture]
public class UnaspectAspectSelectionTests
{
    /// <summary>Counts for one chart with Sun and Moon at a distance of 45 degrees.</summary>
    private static int[] Counts(AspectConfig aspectConfig)
    {
        var config = new ResearchConfig
        {
            EnabledFactorIds = [(int)Factors.Sun, (int)Factors.Moon],
            InquiryId = (int)InquiriesEnum.Unaspect,
            HouseSystemId = (int)HouseSystems.Placidus,
            CalculationConfigJson = "{}",
            EnabledAspectIds = aspectConfig.UsedAspectIds(),
            UnaspectOrbOverride = 3.0
        };
        var folder = Directory.CreateTempSubdirectory("EnigmaUnaspect").FullName;
        try
        {
            using (var file = ResultsBinaryFile.Create(folder, config, 1))
            {
                const int recordPrefix = 16;
                var buffer = new byte[file.RecordSize];
                buffer[8] = 1;   // real data
                var offset = ResultsBinaryFile.WriteCoordBytes(10.0, 0, 1, 0, 0, buffer, recordPrefix);
                ResultsBinaryFile.WriteCoordBytes(55.0, 0, 1, 0, 0, buffer, offset);
                file.OpenForWriting();
                file.WriteRecord(0, buffer);
                file.CloseForWriting();
            }
            var result = (AnalysisResult.Unaspect)new AnalysisOrchestrator()
                .RunWith(folder, config.ToJson(), (int)InquiriesEnum.Unaspect);
            return result.Result.Counts.Select(c => c.DataCount).ToArray();
        }
        finally
        {
            // The orchestrator leaves the memory-mapped file open until it is collected.
            GC.Collect();
            GC.WaitForPendingFinalizers();
            try { Directory.Delete(folder, true); }
            catch (IOException) { /* only a temporary folder */ }
            catch (UnauthorizedAccessException) { /* only a temporary folder */ }
        }
    }

    [Test]
    public void UsedAspectIds_ContainsOnlyAspectsInUse()
    {
        int[] expected = [(int)Aspects.Conjunction, (int)Aspects.Opposition, (int)Aspects.Trine, (int)Aspects.Square,
            (int)Aspects.Sextile, (int)Aspects.Inconjunct];
        Assert.That(AspectConfig.Default.UsedAspectIds(), Is.EqualTo(expected.Order()));
    }

    [Test]
    public void AspectNotInUse_IsIgnored() => Assert.That(Counts(AspectConfig.Default), Is.EqualTo(new[] { 1, 1 }));

    [Test]
    public void AspectInUse_IsCounted()
    {
        var settings = AspectConfig.DefaultSettings.Select(s => s with { IsUsed = s.Aspect == Aspects.Semisquare }).ToList();
        Assert.That(Counts(new AspectConfig(settings)), Is.EqualTo(new[] { 0, 0 }));
    }
}
