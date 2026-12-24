// HoroscopeRepository.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using EnigmaWin.Sources.Data.Db;
using EnigmaWin.Sources.Domain;

namespace EnigmaWin.Sources.Data.Horoscope;

public sealed class HoroscopeRepository(IDbConnectionFactory factory) : IHoroscopeRepository
{
    public async Task<IEnumerable<Domain.Horoscope>> FetchAllAsync()
    {
        using var conn = factory.Create();
        var horoscopes = (await conn.QueryAsync<Domain.Horoscope>(
            "SELECT * FROM Horoscope ORDER BY Name")).ToList();

        if (horoscopes.Count == 0) return horoscopes;

        var allDateTimes = (await conn.QueryAsync<HoroscopeDateTime>(
            "SELECT * FROM HoroscopeDateTime")).ToList();

        var dtMap = allDateTimes
            .GroupBy(dt => dt.HoroscopeId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<HoroscopeDateTime>)g.ToList());

        return horoscopes.Select(h => dtMap.TryGetValue(h.Id, out var dts)
            ? h with { DateTimes = dts }
            : h).ToList();
    }

    public async Task<Domain.Horoscope?> FetchAsync(Guid id)
    {
        using var conn = factory.Create();
        var horoscope = await conn.QuerySingleOrDefaultAsync<Domain.Horoscope>(
            "SELECT * FROM Horoscope WHERE Id = @Id", new { Id = id });
        if (horoscope is null) return null;

        var dateTimes = await conn.QueryAsync<HoroscopeDateTime>(
            "SELECT * FROM HoroscopeDateTime WHERE HoroscopeId = @Id", new { Id = id });
        return horoscope with { DateTimes = dateTimes.ToList() };
    }

    public async Task AddAsync(Domain.Horoscope horoscope)
    {
        using var conn = factory.Create();
        await conn.ExecuteAsync("""
            INSERT INTO Horoscope (Id, Name, Category, Notes, Source, RoddenRating, PlaceName, Country, Latitude, Longitude)
            VALUES (@Id, @Name, @Category, @Notes, @Source, @RoddenRating, @PlaceName, @Country, @Latitude, @Longitude)
            """, horoscope);
    }

    public async Task UpdateAsync(Domain.Horoscope horoscope)
    {
        using var conn = factory.Create();
        await conn.ExecuteAsync("""
            UPDATE Horoscope SET
                Name         = @Name,
                Category     = @Category,
                Notes        = @Notes,
                Source       = @Source,
                RoddenRating = @RoddenRating,
                PlaceName    = @PlaceName,
                Country      = @Country,
                Latitude     = @Latitude,
                Longitude    = @Longitude
            WHERE Id = @Id
            """, horoscope);
    }

    private const string ExclusiveEventIds = """
        SELECT EventId FROM HoroscopeEvent WHERE HoroscopeId = @Id
        EXCEPT
        SELECT EventId FROM HoroscopeEvent WHERE HoroscopeId <> @Id
        """;

    public async Task<IReadOnlyList<Guid>> FetchExclusiveEventIdsAsync(Guid id)
    {
        using var conn = factory.Create();
        return (await conn.QueryAsync<Guid>(ExclusiveEventIds, new { Id = id })).ToList();
    }

    public async Task DeleteAsync(Guid id)
    {
        using var conn = factory.Create();
        using var tx = conn.BeginTransaction();
        await conn.ExecuteAsync($"DELETE FROM ChartEvent WHERE Id IN ({ExclusiveEventIds})", new { Id = id }, tx);
        await conn.ExecuteAsync("DELETE FROM Horoscope WHERE Id = @Id", new { Id = id }, tx);
        tx.Commit();
    }

    public async Task AddDateTimeAsync(Guid horoscopeId, HoroscopeDateTime dateTime)
    {
        using var conn = factory.Create();
        using var tx = conn.BeginTransaction();

        if (dateTime.IsPreferred)
            await conn.ExecuteAsync(
                "UPDATE HoroscopeDateTime SET IsPreferred = 0 WHERE HoroscopeId = @HoroscopeId",
                new { HoroscopeId = horoscopeId }, tx);

        await conn.ExecuteAsync("""
            INSERT INTO HoroscopeDateTime
                (Id, HoroscopeId, JulianDate, TimeZoneIdentifier, TimeIsUnknown, IsPreferred, Label, OriginalInput)
            VALUES
                (@Id, @HoroscopeId, @JulianDate, @TimeZoneIdentifier, @TimeIsUnknown, @IsPreferred, @Label, @OriginalInput)
            """, dateTime with { HoroscopeId = horoscopeId }, tx);

        tx.Commit();
    }

    public async Task SetPreferredAsync(Guid dateTimeId, Guid horoscopeId)
    {
        using var conn = factory.Create();
        using var tx = conn.BeginTransaction();

        await conn.ExecuteAsync(
            "UPDATE HoroscopeDateTime SET IsPreferred = 0 WHERE HoroscopeId = @HoroscopeId",
            new { HoroscopeId = horoscopeId }, tx);

        await conn.ExecuteAsync(
            "UPDATE HoroscopeDateTime SET IsPreferred = 1 WHERE Id = @Id",
            new { Id = dateTimeId }, tx);

        tx.Commit();
    }

    public async Task UpdateDateTimeAsync(HoroscopeDateTime dateTime)
    {
        using var conn = factory.Create();
        await conn.ExecuteAsync("""
            UPDATE HoroscopeDateTime SET
                JulianDate         = @JulianDate,
                TimeZoneIdentifier = @TimeZoneIdentifier,
                TimeIsUnknown      = @TimeIsUnknown,
                IsPreferred        = @IsPreferred,
                Label              = @Label,
                OriginalInput      = @OriginalInput
            WHERE Id = @Id
            """, dateTime);
    }

    public async Task DeleteDateTimeAsync(Guid dateTimeId)
    {
        using var conn = factory.Create();
        await conn.ExecuteAsync("DELETE FROM HoroscopeDateTime WHERE Id = @Id", new { Id = dateTimeId });
    }
}
