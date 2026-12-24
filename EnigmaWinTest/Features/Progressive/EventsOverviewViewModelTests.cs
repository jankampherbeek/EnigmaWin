// EventsOverviewViewModelTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using EnigmaWin.Sources.AppShell.Navigation;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Data.Event;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Progressive.Events;
using EnigmaWin.Sources.Features.Progressive.Events.UI;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWintest.Features.ImportExport;

namespace EnigmaWintest.Features.Progressive;

[TestFixture]
public class EventsOverviewViewModelTests
{
    private readonly Guid _horoscopeId = Guid.NewGuid();
    private EventStore _store = null!;
    private EventsOrchestrator _orchestrator = null!;
    private ChartSession _charts = null!;
    private NavigationService _navigation = null!;
    private ProgressiveSession _session = null!;
    private EventsOverviewViewModel _viewModel = null!;

    [SetUp]
    public async Task SetUp()
    {
        var horoscopes = new InMemoryHoroscopeRepository();
        await horoscopes.AddAsync(new Horoscope { Id = _horoscopeId, Name = "Test" });
        _store = new EventStore();
        _orchestrator = new EventsOrchestrator(_store);
        await _orchestrator.CreateAsync(new EventValues(Title: "First", JulianDate: 2450000.5, TimeZoneIdentifier: "+00:00"), _horoscopeId);
        await _orchestrator.CreateAsync(new EventValues(Title: "Second", JulianDate: 2460000.5, TimeZoneIdentifier: "+00:00"), _horoscopeId);
        _session = new ProgressiveSession();
        var rosetta = new Rosetta();   // no language: SetLanguage changes the decimal separator for all tests
        _navigation = new NavigationService(new UnsavedChangesGuard(rosetta));
        _charts = new ChartSession();
        // Same name as the stored horoscope, but not stored itself.
        _charts.Add("Test", null!, 0.0, 0.0, 0.0);
        _charts.Add("Test", null!, 0.0, 0.0, 0.0, _horoscopeId);
        _viewModel = new EventsOverviewViewModel(_orchestrator, horoscopes, _charts, _session, _navigation, rosetta);
        await _viewModel.LoadEventsAsync();
    }

    [Test]
    public async Task EditingTheSelectedEventUpdatesTheSelection()
    {
        _viewModel.SelectEvent(_viewModel.EventRows[0].Event);

        await _orchestrator.UpdateValuesAsync(_viewModel.EventRows[0].Event,
            new EventValues(Title: "Changed", JulianDate: 2451111.5, TimeZoneIdentifier: "+00:00"));
        await _viewModel.LoadEventsAsync();

        Assert.Multiple(() =>
        {
            Assert.That(_session.SelectedEvent?.Title, Is.EqualTo("Changed"));
            Assert.That(_session.SelectedEvent?.JulianDate, Is.EqualTo(2451111.5));
            Assert.That(_viewModel.EventRows[0].IsSelected, Is.True);
        });
    }

    [Test]
    public async Task DeletingAnEventRemovesItFromListAndSelection()
    {
        _viewModel.SelectEvent(_viewModel.EventRows[0].Event);

        await _viewModel.DeleteEventAsync(_viewModel.EventRows[0].Event);

        Assert.Multiple(() =>
        {
            Assert.That(_viewModel.EventRows.Select(r => r.Title), Is.EqualTo(new[] { "Second" }));
            Assert.That(_session.SelectedEvent, Is.Null);
        });
    }

    [Test]
    public void AnEventCanBeCreatedForAStoredHoroscope()
    {
        Assert.That(_viewModel.IsNotStored, Is.False);
        _viewModel.NavigateToCreateEventCommand.Execute(null);

        Assert.That(_navigation.CurrentDetailParameter, Is.EqualTo(new ProgressiveEventNavigationParameter(_horoscopeId)));
    }

    [Test]
    public async Task NoEventCanBeCreatedAfterSwitchingToAChartThatIsNotStored()
    {
        _viewModel.SelectEvent(_viewModel.EventRows[0].Event);
        _viewModel.SelectedChart = _charts.Charts[0];
        await _viewModel.LoadEventsAsync();

        Assert.Multiple(() =>
        {
            Assert.That(_viewModel.NavigateToCreateEventCommand.CanExecute(null), Is.False);
            Assert.That(_viewModel.IsNotStored, Is.True);
            Assert.That(_viewModel.EventRows, Is.Empty);
            Assert.That(_session.SelectedEvent, Is.Null);
        });
    }

    private sealed class EventStore : IEventRepository
    {
        private readonly Dictionary<Guid, ChartEvent> _events = [];

        // As the database does: a new instance of the horoscope ids for each fetch.
        public Task<IEnumerable<ChartEvent>> FetchAllAsync() => Task.FromResult<IEnumerable<ChartEvent>>(
            _events.Values.Select(e => e with { HoroscopeIds = e.HoroscopeIds.ToList() }).ToList());
        public Task<ChartEvent?> FetchAsync(Guid id) => Task.FromResult(_events.GetValueOrDefault(id));
        public Task AddAsync(ChartEvent chartEvent)    { _events.Add(chartEvent.Id, chartEvent); return Task.CompletedTask; }
        public Task UpdateAsync(ChartEvent chartEvent) { _events[chartEvent.Id] = chartEvent;    return Task.CompletedTask; }
        public Task DeleteAsync(Guid id)               { _events.Remove(id);                     return Task.CompletedTask; }
        public Task LinkAsync(Guid horoscopeId, Guid eventId)   => throw new NotSupportedException();
        public Task UnlinkAsync(Guid horoscopeId, Guid eventId) => throw new NotSupportedException();
    }
}
