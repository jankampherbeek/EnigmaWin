// RadixSearchViewModelTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.AppShell.Navigation;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Radix.RadixSearch.UI;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWintest.Features.ImportExport;
using NUnit.Framework;

namespace EnigmaWinTest.Features.Radix.RadixSearch;

[TestFixture]
public class RadixSearchViewModelTests
{
    private readonly Guid _firstId  = Guid.NewGuid();
    private readonly Guid _secondId = Guid.NewGuid();
    private InMemoryHoroscopeRepository _repository = null!;
    private ChartSession _session = null!;
    private readonly ProgressiveSession _progressiveSession = new();
    private NavigationService _navigation = null!;
    private RadixSearchViewModel _viewModel = null!;

    [SetUp]
    public async Task SetUp()
    {
        // The same name twice: charts must be matched by id.
        _repository = new InMemoryHoroscopeRepository();
        await _repository.AddAsync(new Horoscope { Id = _firstId,  Name = "Test" });
        await _repository.AddAsync(new Horoscope { Id = _secondId, Name = "Test" });
        _session = new ChartSession();
        _session.Add("Test", null!, 0.0, 0.0, 0.0, _secondId);
        var rosetta = new Rosetta();
        _navigation = new NavigationService(new UnsavedChangesGuard(rosetta));
        _viewModel = new RadixSearchViewModel(_repository, _navigation, _session, rosetta, _progressiveSession);
        await _viewModel.SearchAsync();
    }

    private HoroscopeSearchRow Row(Guid id) => _viewModel.SearchResults.Single(r => r.HoroscopeId == id);

    [Test]
    public async Task EditOpensTheEditScreenWithTheHoroscopeAndItsSessionChart()
    {
        await _viewModel.EditAsync(Row(_secondId));

        Assert.Multiple(() =>
        {
            Assert.That(_session.EditingHoroscope?.Id, Is.EqualTo(_secondId));
            Assert.That(_session.EditingNamedChart, Is.EqualTo(_session.Charts[0]));
            Assert.That(_navigation.CurrentDetailRoute, Is.EqualTo(AppRoutes.RadixEdit));
        });
    }

    [Test]
    public async Task EditOfAHoroscopeOutsideTheSessionHasNoSessionChart()
    {
        await _viewModel.EditAsync(Row(_firstId));

        Assert.Multiple(() =>
        {
            Assert.That(_session.EditingHoroscope?.Id, Is.EqualTo(_firstId));
            Assert.That(_session.EditingNamedChart, Is.Null);
        });
    }

    [Test]
    public async Task EditOfAMissingHoroscopeShowsAnError()
    {
        var row = Row(_firstId);
        await _repository.DeleteAsync(_firstId);

        await _viewModel.EditAsync(row);

        Assert.Multiple(() =>
        {
            Assert.That(_viewModel.HasErrorMessage, Is.True);
            Assert.That(_session.EditingHoroscope, Is.Null);
        });
    }

    [Test]
    public async Task DeleteMentionsTheEventsAndClearsADeletedSelectedEvent()
    {
        var row = Row(_firstId);
        var withoutEvents = await _viewModel.DeleteMessageForAsync(row);
        var chartEvent = new ChartEvent { Title = "Event" };
        _repository.ExclusiveEventIds[_firstId] = [chartEvent.Id];
        _progressiveSession.Select(chartEvent);

        var withEvents = await _viewModel.DeleteMessageForAsync(row);
        await _viewModel.DeleteAsync(row);

        Assert.Multiple(() =>
        {
            Assert.That(withEvents, Does.StartWith(withoutEvents).And.Length.GreaterThan(withoutEvents.Length));
            Assert.That(_progressiveSession.SelectedEvent, Is.Null);
        });
    }

    [Test]
    public async Task DeleteRemovesTheHoroscopeAndOnlyItsOwnSessionCharts()
    {
        await _viewModel.DeleteAsync(Row(_firstId));
        Assert.That(_session.Charts, Has.Count.EqualTo(1));

        await _viewModel.DeleteAsync(Row(_secondId));

        Assert.Multiple(() =>
        {
            Assert.That(_session.Charts, Is.Empty);
            Assert.That(_viewModel.SearchResults, Is.Empty);
        });
        Assert.That(await _repository.FetchAllAsync(), Is.Empty);
    }
}
