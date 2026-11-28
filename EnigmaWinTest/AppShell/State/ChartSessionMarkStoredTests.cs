// ChartSessionMarkStoredTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Domain;

namespace EnigmaWintest.AppShell.State;

/// <summary>Tests for storing a session chart that was calculated but not saved.</summary>
[TestFixture]
public class ChartSessionMarkStoredTests
{
    [Test]
    public void MarkStored_KeepsIdentityAndClearsSaveData()
    {
        var session = new ChartSession();
        var horoscope = new Horoscope { Name = "Test" };
        var saveData = new HoroscopeSaveData(horoscope, new HoroscopeDateTime { HoroscopeId = horoscope.Id });
        session.Add("Test", null!, 52.2, 6.9, 0.0, saveData: saveData);
        var chart = session.Charts[0];

        session.MarkStored(chart, horoscope.Id);

        Assert.Multiple(() =>
        {
            Assert.That(session.Charts, Has.Count.EqualTo(1));
            Assert.That(session.Charts[0].Id, Is.EqualTo(chart.Id));
            Assert.That(session.Charts[0].HoroscopeId, Is.EqualTo(horoscope.Id));
            Assert.That(session.Charts[0].SaveData, Is.Null);
            Assert.That(session.Selected?.Id, Is.EqualTo(chart.Id));
            Assert.That(session.Selected?.HoroscopeId, Is.EqualTo(horoscope.Id));
        });
    }

    [Test]
    public void MarkStored_UnknownChartDoesNothing()
    {
        var session = new ChartSession();
        session.Add("Test", null!, 0.0, 0.0, 0.0);
        var other = new NamedChart(Guid.NewGuid(), "Other", null!, 0.0, 0.0, 0.0);

        session.MarkStored(other, Guid.NewGuid());

        Assert.That(session.Charts[0].HoroscopeId, Is.Null);
    }
}
