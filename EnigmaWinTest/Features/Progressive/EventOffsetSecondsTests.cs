// EventOffsetSecondsTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System.Linq;
using EnigmaWin.Sources.AppShell.Navigation;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Features.Location;
using EnigmaWin.Sources.Features.Progressive.Events;
using EnigmaWin.Sources.Features.Progressive.Events.UI;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWintest.Features.ImportExport;

namespace EnigmaWintest.Features.Progressive;

/// <summary>The seconds of the offset from UT count, for instance +0:19:32 for Amsterdam before 1937.</summary>
[TestFixture]
public class EventOffsetSecondsTests
{
    private static readonly LocationCity Amsterdam =
        new(1, "NL", "Amsterdam", 52.37403, 4.88969, null, null, 1, "Europe/Amsterdam");

    private InMemoryEventRepository _store = null!;
    private EventsOrchestrator _orchestrator = null!;
    private NavigationService _navigation = null!;
    private Rosetta _rosetta = null!;

    [SetUp]
    public void SetUp()
    {
        _store = new InMemoryEventRepository();
        _orchestrator = new EventsOrchestrator(_store);
        _rosetta = new Rosetta();
        _navigation = new NavigationService(new UnsavedChangesGuard(_rosetta));
    }

    [Test]
    public async Task OffsetSeconds_AreCalculatedStoredAndReadBack()
    {
        var input = new EventInputViewModel(_orchestrator, _navigation, _rosetta, Guid.NewGuid())
        {
            EventTitle = "Test", Year = "1930", Month = 1, Day = 15, Hour = 12, Minute = 0, Second = 0
        };
        input.SelectCity(Amsterdam);   // the city after the date: the offset has to be the one for 1930

        Assert.That((input.OffsetHour, input.OffsetMinute, input.OffsetSecond), Is.EqualTo((0, 19, 32)));

        await input.CreateCommand.ExecuteAsync(null);
        var stored = (await _store.FetchAllAsync()).Single();
        var localJd = SEWrapper.JulianDay(new AstronomicalDate(1930, 1, 15), new AstronomicalTime(12, 0, 0));
        Assert.That(stored.JulianDate, Is.EqualTo(localJd - 1172.0 / 86_400.0).Within(1e-8));
        Assert.That(stored.TimeZoneIdentifier, Is.EqualTo("+00:19:32"));
        Assert.That(stored.OriginalInput, Does.Contain("(UT+00:19:32)"));

        var edit = new EventEditViewModel(_orchestrator, _navigation, _rosetta, stored);
        Assert.That((edit.Hour, edit.Minute, edit.Second), Is.EqualTo((12, 0, 0)));
        Assert.That((edit.OffsetHour, edit.OffsetMinute, edit.OffsetSecond), Is.EqualTo((0, 19, 32)));
    }

    [Test]
    public void AstronomicalTime_CarriesSixtySeconds()
    {
        var time = new AstronomicalTime(11.9999999999);
        Assert.That((time.Hour, time.Minute, time.Second), Is.EqualTo((12, 0, 0)));
    }
}
