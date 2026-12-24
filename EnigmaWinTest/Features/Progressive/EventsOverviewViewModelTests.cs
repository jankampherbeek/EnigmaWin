// EventsOverviewViewModelTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.ComponentModel;
using EnigmaWin.Sources.AppShell.Navigation;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Data.Event;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Config;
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
        _viewModel = new EventsOverviewViewModel(_orchestrator, horoscopes, new OneChartSession(), _session,
            new NavigationService(new UnsavedChangesGuard(rosetta)), rosetta);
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

    private sealed class OneChartSession : IChartSession
    {
        private readonly NamedChart _chart = new(Guid.NewGuid(), "Test", null!, 0.0, 0.0, 0.0);
        public event PropertyChangedEventHandler? PropertyChanged { add { } remove { } }
        public IReadOnlyList<NamedChart> Charts => [_chart];
        public NamedChart? Selected => _chart;
        public FullChart? SelectedChart => null;
        public Horoscope? EditingHoroscope { get; set; }
        public NamedChart? EditingNamedChart { get; set; }
        public void Add(string name, FullChart chart, double latitude, double longitude, double height, Guid? horoscopeId = null,
                        HoroscopeSaveData? saveData = null, double timeZoneOffsetHours = 0.0, bool gregorian = true) =>
            throw new NotSupportedException();
        public void Select(NamedChart namedChart) { }
        public void Replace(NamedChart old, string newName, FullChart newChart, double latitude, double longitude, double height,
                            Guid? horoscopeId = null, double? timeZoneOffsetHours = null, bool? gregorian = null) { }
        public void Remove(NamedChart namedChart) { }
        public void RemoveByName(string name) { }
        public void MarkStored(NamedChart namedChart, Guid horoscopeId) { }
        public void Clear() { }
        public void RecalculateAll(IReadOnlyList<Factors> factorsToUse, CalculationConfig calculationConfig) { }
    }
}
