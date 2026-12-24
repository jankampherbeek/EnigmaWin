// HoroscopeDeletionTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using Dapper;
using EnigmaWin.Sources.Data.Db;
using EnigmaWin.Sources.Data.Event;
using EnigmaWin.Sources.Data.Horoscope;
using EnigmaWin.Sources.Domain;
using EnigmaWintest.Features.Config;

namespace EnigmaWintest.Data;

/// <summary>Integration tests for deleting horoscopes with events, using an in-memory SQLite database.</summary>
[TestFixture]
public class HoroscopeDeletionTests
{
    private readonly Guid _first  = Guid.NewGuid();
    private readonly Guid _second = Guid.NewGuid();
    private InMemoryDbConnectionFactory _factory = null!;
    private HoroscopeRepository _horoscopes = null!;
    private EventRepository _events = null!;

    [SetUp]
    public async Task SetUp()
    {
        _factory = new InMemoryDbConnectionFactory();
        new DatabaseInitializer(_factory).Initialize();
        _horoscopes = new HoroscopeRepository(_factory);
        _events = new EventRepository(_factory);
        await _horoscopes.AddAsync(new Horoscope { Id = _first,  Name = "First" });
        await _horoscopes.AddAsync(new Horoscope { Id = _second, Name = "Second" });
        await _events.AddAsync(new ChartEvent { Title = "Only first",  HoroscopeIds = [_first] });
        await _events.AddAsync(new ChartEvent { Title = "Only second", HoroscopeIds = [_second] });
        await _events.AddAsync(new ChartEvent { Title = "Shared",      HoroscopeIds = [_first, _second] });
    }

    [TearDown]
    public void TearDown() => _factory.Dispose();

    private async Task<string[]> TitlesAsync() => (await _events.FetchAllAsync()).Select(e => e.Title).Order().ToArray();

    [Test]
    public async Task DeleteAlsoDeletesTheEventsOfOnlyThatHoroscope()
    {
        Assert.That(await _horoscopes.FetchExclusiveEventIdsAsync(_first), Has.Count.EqualTo(1));

        await _horoscopes.DeleteAsync(_first);

        Assert.That(await _horoscopes.FetchAsync(_first), Is.Null);
        Assert.That(await _horoscopes.FetchAsync(_second), Is.Not.Null);
        Assert.That(await TitlesAsync(), Is.EqualTo(new[] { "Only second", "Shared" }));
    }

    [Test]
    public async Task MigrationRemovesOnlyEventsWithoutAHoroscope()
    {
        using (var conn = _factory.Create())
        {
            // The situation left by earlier versions: the horoscope is gone, its event is not.
            await conn.ExecuteAsync("DELETE FROM Horoscope WHERE Id = @Id", new { Id = _first });
            await conn.ExecuteAsync("PRAGMA user_version = 8");
        }
        Assert.That(await TitlesAsync(), Has.Length.EqualTo(3));

        new DatabaseInitializer(_factory).Initialize();

        Assert.That(await TitlesAsync(), Is.EqualTo(new[] { "Only second", "Shared" }));
    }
}
