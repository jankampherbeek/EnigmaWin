// AnalysisExportTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using EnigmaWin.Sources.Features.Shared.Glyphs;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.BlaSchema.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.AltZodiacStart.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Aspects.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Countings.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Declinations.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Enneagram.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Export;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.FixStars.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.HarmonicExactAspects.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.HarmonicOrbs.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Harmonics.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Lots.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Midpoints.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Parans.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.VSP.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.ZodiacDivisions.UI;
using EnigmaWin.Sources.Features.Shared.Conversion;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWin.Sources.Features.Shared.UI;
using EnigmaWintest.TestSupport;
using PdfSharp.Pdf.IO;

namespace EnigmaWintest.Features.Radix.RadixAnalysis.Export;

/// <summary>Export of the analyses to PNG and PDF.</summary>
[TestFixture]
[Apartment(ApartmentState.STA)]
public class AnalysisExportTests
{
    private static readonly ChartCaption Caption = new("Test", "Placidus \u00b7 Geocentric \u00b7 Tropical");

    private string _decimalLanguage = "en";

    [SetUp]
    public void SetUp()
    {
        _decimalLanguage = DecimalFormat.Language;
        SeTestSetup.Initialize();
        // The glyph font is a resource of the application.
        try
        {
            Application.ResourceAssembly = typeof(AnalysisExporter).Assembly;
        }
        catch (InvalidOperationException)
        {
            // Already set by another test: the drawings then show empty boxes for the glyphs, which does not matter here.
        }
    }

    [TearDown]
    public void TearDown() => DecimalFormat.Language = _decimalLanguage;

    // ── File name ───────────────────────────────────────────────────────────

    [TestCase("Aspecten", "", "Aspecten")]
    [TestCase("Declinaties", "Diagram", "Declinaties - Diagram")]
    [TestCase("Enneagram", "enneagram", "Enneagram")]
    [TestCase("A/B: C?", "D\\E", "A B C - D E")]
    public void BaseName_ShowsAnalysisAndPart(string analysis, string part, string expected) =>
        Assert.That(AnalysisExportName.BaseName(analysis, part), Is.EqualTo(expected));

    // ── Texts ───────────────────────────────────────────────────────────────

    [Test]
    public void Runs_SeparateGlyphsFromText()
    {
        Assert.Multiple(() =>
        {
            Assert.That(ExportText.Runs("12\u00b0 \uE001"), Is.EqualTo(new[] { new ExportTextRun("12\u00b0 ", false), new ExportTextRun("\uE001", true) }));
            Assert.That(ExportText.Runs(""), Is.Empty);
        });
    }

    [Test]
    public void Wrap_SplitsOnlyAtSeparator()
    {
        Assert.Multiple(() =>
        {
            Assert.That(ExportText.Wrap("aa bb cc", " ", 5, t => t.Length), Is.EqualTo(new[] { "aa bb", "cc" }));
            Assert.That(ExportText.Wrap("aaaaaaa b", " ", 5, t => t.Length), Is.EqualTo(new[] { "aaaaaaa", "b" }));
            Assert.That(ExportText.Wrap("a a \u00b7 b b", " \u00b7 ", 4, t => t.Length), Is.EqualTo(new[] { "a a", "b b" }));
        });
    }

    [Test]
    public void LimitWidest_KeepsNarrowColumns()
    {
        Assert.Multiple(() =>
        {
            Assert.That(AnalysisExportLayout.LimitWidest([10, 200, 90], 150), Is.EqualTo(new double[] { 10, 70, 70 }));
            Assert.That(AnalysisExportLayout.LimitWidest([10, 20], 150), Is.EqualTo(new double[] { 10, 20 }));
        });
    }

    [TestCase("nl", "Exporteer Harmonic orbs - Aspecten")]
    [TestCase("en", "Export Harmonic orbs - Aspecten")]
    [TestCase("de", "Harmonic orbs - Aspecten exportieren")]
    [TestCase("fr", "Exporter Harmonic orbs - Aspecten")]
    public void DialogTitle_ShowsNameOfExport(string language, string expected)
    {
        var rosetta = new Rosetta();
        rosetta.SetLanguage(language);
        Assert.That(AnalysisExporter.DialogTitle(rosetta, "Harmonic orbs - Aspecten"), Is.EqualTo(expected));
    }

    // ── Pages ───────────────────────────────────────────────────────────────

    [TestCase(10, 1)]
    [TestCase(100, 3)]
    public void LongTable_IsDividedOverPages(int rowCount, int expectedPages)
    {
        var rows     = Enumerable.Range(1, rowCount).Select(i => (IReadOnlyList<string>)[$"{i}"]).ToList();
        var document = new AnalysisExportDocument("A", "", "A", Caption, [], [new ExportTable("", [new ExportColumn("Nr")], rows)]);
        Assert.That(PageCount(AnalysisExporter.ToPdf(document)), Is.EqualTo(expectedPages));
    }

    [Test]
    public void EmptyTable_IsLeftOut()
    {
        var document = new AnalysisExportDocument("A", "", "A", Caption, [], [new ExportTable("Heading", [new ExportColumn("Nr")], [])]);
        Assert.That(PageCount(AnalysisExporter.ToPdf(document)), Is.EqualTo(1));
    }

    // ── All analyses ────────────────────────────────────────────────────────

    [Test]
    [Category(SeTestSetup.Integration)]
    public void AllAnalyses_AreExported()
    {
        var documents = CreateDocuments();
        Assert.That(documents.Select(d => d.BaseName), Is.Unique);

        Assert.Multiple(() =>
        {
            foreach (var document in documents)
            {
                var name = document.BaseName;
                Assert.That(name, Does.Not.Contain("not found"), name);
                Assert.That(document.Title, Does.Not.Contain("not found"), name);
                foreach (var table in document.Sections.OfType<ExportTable>())
                {
                    Assert.That(table.Rows.All(r => r.Count == table.Columns.Count), Is.True, $"{name}: number of cells");
                    Assert.That(table.Columns.Select(c => c.Header), Has.None.Contains("not found"), name);
                }
                Assert.That(document.Sections.Any(s => s is ExportFigure or ExportTable { Rows.Count: > 0 }), Is.True, $"{name}: empty");

                var png = AnalysisExporter.ToPng(document);
                var pdf = AnalysisExporter.ToPdf(document);
                Assert.That(png, Has.Length.GreaterThan(5000), name);
                Assert.That(PageCount(pdf), Is.GreaterThan(0), name);
            }
        });
    }

    /// <summary>Figures and tables are combined.</summary>
    [Test]
    [Category(SeTestSetup.Integration)]
    public void AnalysesWithDrawing_HaveBothFigureAndTable()
    {
        string[] withDrawing =
        [
            "Aspecten", "Harmonic orbs - Aspecten", "Middelpunten - Bezette middelpunten", "Harmonics - Harmonic tekening",
            "Declinaties - Alle declinaties", "Declinaties - Equivalenten", "Declinaties - Diagram", "Declinaties - Middelpunten",
            "Zodiacale Verdelingen", "Alternatief startpunt dierenriem", "Enneagram - Overzicht", "Venus Sterpunt", "Tellingen"
        ];
        var documents = CreateDocuments().ToDictionary(d => d.BaseName);
        Assert.Multiple(() =>
        {
            foreach (var name in withDrawing)
            {
                Assert.That(documents.ContainsKey(name), Is.True, name);
                if (!documents.TryGetValue(name, out var document)) continue;
                Assert.That(document.Sections.OfType<ExportFigure>(), Is.Not.Empty, name);
                Assert.That(document.Sections.OfType<ExportTable>(), Is.Not.Empty, name);
            }
        });
    }

    /// <summary>The chart and the aspects are exported separately, the aspects with the grid and the columns of the screen.</summary>
    [Test]
    [Category(SeTestSetup.Integration)]
    public void HarmonicOrbs_HasSeparateExportsForChartAndAspects()
    {
        var documents = CreateDocuments().ToDictionary(d => d.BaseName);
        var chart     = documents["Harmonic orbs - Horoscoop"];
        var aspects   = documents["Harmonic orbs - Aspecten"];
        Assert.Multiple(() =>
        {
            Assert.That(chart.Sections, Has.Count.EqualTo(1));
            Assert.That(chart.Sections[0], Is.InstanceOf<ExportFigure>());

            Assert.That(aspects.Sections, Has.Count.EqualTo(2));
            var grid = (AspectGridControl)((ExportFigure)aspects.Sections[0]).Create();
            Assert.That(((System.Windows.Controls.Canvas)grid.Content).Children, Is.Not.Empty);
            var table = (ExportTable)aspects.Sections[1];
            Assert.That(table.Rows, Is.Not.Empty);
            Assert.That(table.Columns.Select(c => c.Header),
                Is.EqualTo(new[] { "Factor 1", "Aspect", "Factor 2", "Orb", "Nauwkeurigheid" }));
        });
    }

    /// <summary>The selected variants of the zodiacal divisions are mentioned in the export and follow the selection.</summary>
    [Test]
    [Category(SeTestSetup.Integration)]
    public void ZodiacDivisions_MentionsSelections()
    {
        var document = CreateDocuments().Single(d => d.BaseName == "Zodiacale Verdelingen");
        Assert.That(document.Details, Is.EqualTo(new[] { "Decanen: Tekens · Dodecatemoria: Origineel · Grenzen: Egyptisch" }));

        var rosetta = new Rosetta();
        rosetta.SetLanguage("nl");
        var vm = new ZodiacDivisionsViewModel(rosetta, new ConfigContext(), new ChartSession());
        var changes = 0;
        vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(vm.SelectionsText)) changes++; };
        vm.UseDecansPlanet     = true;
        vm.UseDodecatsOriginal = false;
        vm.UseBoundsEgyptian   = false;
        Assert.Multiple(() =>
        {
            Assert.That(vm.SelectionsText, Is.EqualTo("Decanen: Planeten · Dodecatemoria: Paulus · Grenzen: Ptolemeus"));
            Assert.That(changes, Is.EqualTo(3));
        });
    }

    /// <summary>The details of the BLA schema show numbers and, for signs, also the glyphs, as in EnigmaApl.</summary>
    [Test]
    [Category(SeTestSetup.Integration)]
    public void BlaSchemaDetails_ShowNumbersAndGlyphs()
    {
        var table = CreateDocuments().SelectMany(d => d.Sections).OfType<ExportTable>()
            .Single(t => t.Rows.Any(r => r[0] == "Zusterteken Asc."));
        Assert.That(table.Rows.Select(r => r[0]), Is.EqualTo(new[]
        {
            "Zusterteken Asc.", "Ingeklemde huizen", "Ingesloten tekens", "Grondtoon", "Heersers Asc. in huizen", "Maan in huis"
        }));
        Assert.Multiple(() =>
        {
            foreach (var index in new[] { 0, 2 })
            {
                var numbers = table.Rows[index][1].Split(" - ", System.StringSplitOptions.RemoveEmptyEntries);
                Assert.That(table.Rows[index][2],
                    Is.EqualTo(string.Join(" ", numbers.Select(n => GlyphSelector.GetGlyphForSign((Signs)int.Parse(n))))));
            }
            Assert.That(table.Rows[0][1], Is.Not.Empty);
            foreach (var index in new[] { 1, 3, 4, 5 }) Assert.That(table.Rows[index][2], Is.Empty);
        });
    }

    /// <summary>The reinforcements of the BLA schema show the word "in" between factor and position, as in EnigmaApl.</summary>
    [Test]
    [Category(SeTestSetup.Integration)]
    public void BlaSchemaReinforcements_ShowConnector()
    {
        var tables = CreateDocuments().Single(d => d.BaseName.EndsWith("Versterkingen"))
            .Sections.OfType<ExportTable>().Where(t => t.Columns.Count == 3).ToList();
        Assert.That(tables, Has.Count.EqualTo(4));
        var rows = tables.SelectMany(t => t.Rows).ToList();
        Assert.That(rows, Is.Not.Empty);
        Assert.That(rows.Select(r => r[1]), Is.All.EqualTo("in"));
    }

    /// <summary>A reception shows both factors, followed by both positions, as in EnigmaApl.</summary>
    [Test]
    [Category(SeTestSetup.Integration)]
    public void BlaSchemaReceptions_ShowFactorsBeforePositions()
    {
        var tables = CreateDocuments().Single(d => d.BaseName.EndsWith("Recepties")).Sections.OfType<ExportTable>().ToList();
        Assert.That(tables, Has.Count.EqualTo(3));
        Assert.That(tables.SelectMany(t => t.Rows), Is.Not.Empty);
        const string glyph = "[\uE000-\uF8FF]";
        Assert.Multiple(() =>
        {
            Assert.That(tables[0].Rows.Select(r => r[0]), Is.All.Match($@"^{glyph} \+ {glyph} = {glyph} \+ {glyph}$"));
            Assert.That(tables.Skip(1).SelectMany(t => t.Rows).Select(r => r[0]), Is.All.Match($@"^{glyph} \+ {glyph} = \d+ \+ \d+$"));
        });
    }

    private static int PageCount(byte[] pdf)
    {
        using var stream   = new MemoryStream(pdf);
        using var document = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
        return document.PageCount;
    }

    /// <summary>One document for each analysis and each tab, for a reference chart.</summary>
    private static List<AnalysisExportDocument> CreateDocuments()
    {
        var rosetta = new Rosetta();
        rosetta.SetLanguage("nl");

        var config = new ConfigContext();
        var active = config.ActiveConfig;
        active.FixStarConfig = active.FixStarConfig with
        {
            FixStarSettings = active.FixStarConfig.FixStarSettings.Select((s, i) => s with { IsUsed = i < 40 }).ToList()
        };

        var input   = ReferenceChartFile.Load().Cases[0].Input;
        var request = input.CalcRequest();
        request.FactorsToUse.Clear();
        request.FactorsToUse.AddRange(ConfigContext.UsedFactors(active));
        var chart   = AstronCalcOrchestrator.PerformCalculation(request);
        var session = new ChartSession();
        session.Add("Test", chart, input.Latitude, input.Longitude, input.Height);
        var selected = session.Selected!;

        var documents = new AnalysisExportDocuments(rosetta);
        var result    = new List<AnalysisExportDocument>();

        var aspectGrid = new AspectGridControl();
        var aspects    = new RadixAspectsViewModel(rosetta, config);
        aspects.GridDataReady += aspectGrid.SetData;
        aspects.LoadChart(chart);
        result.Add(documents.Aspects(aspects, aspectGrid.CreateCopy));

        var orbs = new HarmonicOrbsViewModel(rosetta, config, session);
        result.Add(documents.HarmonicOrbs(orbs));
        orbs.ShowAspectsCommand.Execute(null);
        result.Add(documents.HarmonicOrbs(orbs));

        var exact = new HarmonicExactAspectsViewModel(rosetta, config);
        exact.LoadChart(selected);
        result.Add(documents.HarmonicExactAspects(exact));

        var countings = new CountingsViewModel(rosetta, config);
        countings.LoadChart(selected);
        result.Add(documents.Countings(countings));

        var midpoints = new MidpointsScreenViewModel(rosetta, config);
        midpoints.LoadChart(chart);
        midpoints.SelectDial45Command.Execute(null);
        result.Add(documents.AllMidpoints(midpoints.AllMidpointsViewModel));
        result.Add(documents.OccupiedMidpoints(midpoints.OccupiedMidpointsViewModel, midpoints.OccupiedMidpointsViewModel.LabelDial));

        var harmonics = new HarmonicsScreenViewModel(rosetta, config) { HarmonicNumberText = "5" };
        harmonics.LoadChart(chart);
        result.Add(documents.AllHarmonics(harmonics));
        result.Add(documents.HarmonicMatches(harmonics));
        result.Add(documents.HarmonicAspects(harmonics));
        result.Add(documents.HarmonicDrawing(harmonics));

        var allDeclinations = new AllDeclinationsViewModel(rosetta, config);
        allDeclinations.LoadChart(chart);
        result.Add(documents.AllDeclinations(allDeclinations));
        var parallels = new DeclinationParallelsViewModel(rosetta, config);
        parallels.LoadChart(chart);
        result.Add(documents.DeclinationParallels(parallels));
        var equivalents = new DeclinationLongEquivalentsViewModel(rosetta, config);
        equivalents.LoadChart(chart);
        result.Add(documents.DeclinationEquivalents(equivalents));
        var diagram = new DeclinationDiagramViewModel(rosetta, config);
        diagram.LoadChart(chart);
        result.Add(documents.DeclinationDiagram(diagram));
        var declinationMidpoints = new DeclinationMidpointsViewModel(rosetta, config);
        declinationMidpoints.LoadChart(chart);
        result.Add(documents.DeclinationMidpoints(declinationMidpoints));

        var divisions = new ZodiacDivisionsViewModel(rosetta, config, session);
        divisions.Refresh();
        result.Add(documents.ZodiacDivisions(divisions));
        var zodiacStart = new AltZodiacStartViewModel(rosetta, config, session);
        zodiacStart.Refresh();
        result.Add(documents.AltZodiacStart(zodiacStart));

        result.Add(documents.Lots(new LotsViewModel(rosetta, session)));

        var enneagram = new EnneagramViewModel(rosetta, config, session);
        enneagram.Refresh();
        result.Add(documents.Enneagram(enneagram));
        enneagram.ShowDetailsCommand.Execute(null);
        result.Add(documents.Enneagram(enneagram));

        var vsp = new VspViewModel(rosetta, config, session);
        vsp.Refresh();
        result.Add(documents.Vsp(vsp));

        var fixStars = new FixStarsViewModel(rosetta, config, session);
        fixStars.Calculate();
        result.Add(documents.FixStars(fixStars, matches: false));
        result.Add(documents.FixStars(fixStars, matches: true));
        var parans = new ParansViewModel(rosetta, config, session);
        parans.Calculate();
        result.Add(documents.Parans(parans, matches: false));
        result.Add(documents.Parans(parans, matches: true));

        var schema = new BlaSchemaViewModel(rosetta, config, session) { UseDecanates = true };
        schema.LoadChart(selected);
        foreach (var command in new[]
                 {
                     schema.ShowConfigPositionsCommand, schema.ShowCountsCommand, schema.ShowDispositorsCommand,
                     schema.ShowDetailsCyclesCommand, schema.ShowReinforcementsCommand, schema.ShowReceptionsCommand
                 })
        {
            command.Execute(null);
            result.Add(documents.BlaSchema(schema));
        }
        // Without the application there is no selected chart to take the caption from.
        return result.Select(d => d with { Caption = Caption }).ToList();
    }
}
