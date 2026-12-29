// SynastryInputViewModelTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EnigmaWin.Sources.AppShell.Navigation;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWin.Sources.Features.Synastry;
using EnigmaWin.Sources.Features.Synastry.UI;
using EnigmaWintest.Features.ImportExport;

namespace EnigmaWintest.Features.Synastry;

/// <summary>The search results in the input screen are removed as soon as a second chart is selected.</summary>
[TestFixture]
public class SynastryInputViewModelTests
{
    [Test]
    public async Task SecondChart_RemovesSearchResults()
    {
        var viewModel = await CreateViewModel();
        Assert.That(viewModel.HasNoSearchResults, Is.False, "No text 'no results' before a search.");

        viewModel.SearchText = "anna";
        await viewModel.SearchCommand.ExecuteAsync(null);
        Assert.That(viewModel.SearchResults, Has.Count.EqualTo(2));

        viewModel.AddFromSession(new SynastrySessionRow(Chart("Anna"), false));
        Assert.That(viewModel.SearchResults, Has.Count.EqualTo(2), "The first chart keeps the results.");

        viewModel.AddFromSession(new SynastrySessionRow(Chart("Anna"), false));
        Assert.That(viewModel.SearchResults, Has.Count.EqualTo(2), "A duplicate is ignored.");

        viewModel.AddFromSession(new SynastrySessionRow(Chart("Hanna"), false));
        Assert.Multiple(() =>
        {
            Assert.That(viewModel.SelectedCharts, Has.Count.EqualTo(2));
            Assert.That(viewModel.SearchResults, Is.Empty);
            Assert.That(viewModel.HasSearchResults, Is.False);
            Assert.That(viewModel.HasNoSearchResults, Is.False);
            Assert.That(viewModel.SearchText, Is.Empty);
        });
    }

    [Test]
    public async Task SearchWithoutMatch_ShowsNoResults()
    {
        var viewModel = await CreateViewModel();
        viewModel.SearchText = "xyz";
        await viewModel.SearchCommand.ExecuteAsync(null);

        Assert.That(viewModel.HasNoSearchResults, Is.True);
    }

    private static async Task<SynastryInputViewModel> CreateViewModel()
    {
        var repository = new InMemoryHoroscopeRepository();
        await repository.AddAsync(new Horoscope { Name = "Anna", Latitude = 52.0, Longitude = 6.0 });
        await repository.AddAsync(new Horoscope { Name = "Hanna", Latitude = 52.0, Longitude = 6.0 });
        return new SynastryInputViewModel(
            repository, new NavigationService(new UnsavedChangesGuard(() => UnsavedChangesChoice.Cancel)),
            new SynastryModel(), new ConfigContext(), new ChartSession(), new KeyRosetta());
    }

    private static NamedChart Chart(string name)
    {
        var cusp   = new FullCuspPosition(250.0, 0.0, 0.0, new HorizontalPosition(0.0, 0.0));
        var houses = new HousePositions([], cusp, cusp, cusp, cusp);
        return new NamedChart(Guid.NewGuid(), name,
            new FullChart(new Dictionary<Factors, FullFactorPosition>(), houses, 0, 0, 23.5), 0.0, 0.0, 0.0);
    }

    private sealed class KeyRosetta : IRosetta
    {
        public void SetLanguage(string language) { }
        public string GetLanguage() => "en";
        public string GetText(RbFile file, string key) => key;
    }
}
