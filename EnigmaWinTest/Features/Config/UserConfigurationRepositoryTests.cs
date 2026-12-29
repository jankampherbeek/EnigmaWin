// UserConfigurationRepositoryTests.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using EnigmaWin.Sources.Data.Db;
using EnigmaWin.Sources.Data.UserConfiguration;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Config;
using Microsoft.Data.Sqlite;

namespace EnigmaWintest.Features.Config;

/// <summary>
/// Integration tests for UserConfigurationRepository using an in-memory SQLite database.
/// </summary>
[TestFixture]
public class UserConfigurationRepositoryTests : IDisposable
{
    private InMemoryDbConnectionFactory _factory = null!;
    private UserConfigurationRepository _repo = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new InMemoryDbConnectionFactory();
        // Use the production schema and migrations so the tests never drift from the real database.
        new DatabaseInitializer(_factory).Initialize();
        _repo = new UserConfigurationRepository(_factory);
    }

    [TearDown]
    public void TearDown() => _factory.Dispose();

    public void Dispose() => _factory?.Dispose();

    // â”€â”€ Add â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Test]
    public async Task Add_FirstConfig_IsSetActive()
    {
        var config = await _repo.AddAsync("First");
        Assert.That(config.IsActive, Is.True);
    }

    [Test]
    public async Task Add_SecondConfig_IsNotActive()
    {
        await _repo.AddAsync("First");
        var second = await _repo.AddAsync("Second");
        Assert.That(second.IsActive, Is.False);
    }

    [Test]
    public async Task Add_SetsName()
    {
        var config = await _repo.AddAsync("My Config");
        Assert.That(config.Name, Is.EqualTo("My Config"));
    }

    [Test]
    public async Task Add_WithCopyFrom_CopiesCalculationConfig()
    {
        var source = await _repo.AddAsync("Source");
        source.CalculationConfig = CalculationConfig.Default with
        {
            HouseSystem = HouseSystems.Koch
        };
        await _repo.UpdateAsync(source);

        var copy = await _repo.AddAsync("Copy", source);
        Assert.That(copy.CalculationConfig.HouseSystem, Is.EqualTo(HouseSystems.Koch));
    }

    // â”€â”€ FetchAll â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Test]
    public async Task FetchAll_EmptyDb_ReturnsEmptyList()
    {
        var all = await _repo.FetchAllAsync();
        Assert.That(all, Is.Empty);
    }

    [Test]
    public async Task FetchAll_ReturnsAllConfigs()
    {
        await _repo.AddAsync("Alpha");
        await _repo.AddAsync("Beta");
        var all = await _repo.FetchAllAsync();
        Assert.That(all.Count, Is.EqualTo(2));
    }

    [Test]
    public async Task FetchAll_IsSortedByName()
    {
        await _repo.AddAsync("Zebra");
        await _repo.AddAsync("Alpha");
        var all = await _repo.FetchAllAsync();
        Assert.That(all[0].Name, Is.EqualTo("Alpha"));
        Assert.That(all[1].Name, Is.EqualTo("Zebra"));
    }

    // â”€â”€ FetchActive â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Test]
    public async Task FetchActive_NoConfigs_ReturnsNull()
    {
        var active = await _repo.FetchActiveAsync();
        Assert.That(active, Is.Null);
    }

    [Test]
    public async Task FetchActive_ReturnsActiveConfig()
    {
        var added = await _repo.AddAsync("Only");
        var active = await _repo.FetchActiveAsync();
        Assert.That(active!.Id, Is.EqualTo(added.Id));
    }

    // â”€â”€ Update â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Test]
    public async Task Update_PersistsChangedName()
    {
        var config = await _repo.AddAsync("Original");
        config.Name = "Renamed";
        await _repo.UpdateAsync(config);

        var fetched = (await _repo.FetchAllAsync()).First();
        Assert.That(fetched.Name, Is.EqualTo("Renamed"));
    }

    [Test]
    public async Task Update_PersistsCalculationConfig()
    {
        var config = await _repo.AddAsync("Test");
        config.CalculationConfig = CalculationConfig.Default with
        {
            HouseSystem = HouseSystems.Regiomontanus
        };
        await _repo.UpdateAsync(config);

        var fetched = (await _repo.FetchAllAsync()).First();
        Assert.That(fetched.CalculationConfig.HouseSystem, Is.EqualTo(HouseSystems.Regiomontanus));
    }

    /// <summary>Lists of factors that were saved in another order are read in the standard order.</summary>
    [Test]
    public async Task FetchActive_FactorsAreInStandardOrder()
    {
        var config = await _repo.AddAsync("Order");
        config.FactorConfig = new FactorConfig(config.FactorConfig.Settings.OrderBy(s => (int)s.Factor).ToList());
        var saved = config.ProgressionsConfig;
        Factors[] oldOrder = [Factors.Sun, Factors.Chiron, Factors.NorthNode];
        config.ProgressionsConfig = saved with
        {
            Transits = saved.Transits with { Factors = oldOrder },
            ProgressiveCalendar = saved.ProgressiveCalendar with { RadixFactors = oldOrder }
        };
        await _repo.UpdateAsync(config);

        var fetched = await _repo.FetchActiveAsync();
        Factors[] expected = [Factors.Sun, Factors.NorthNode, Factors.Chiron];
        using (Assert.EnterMultipleScope())
        {
            Assert.That(fetched!.FactorConfig.Settings.Select(s => s.Factor), Is.EqualTo(FactorsExtensions.StandardOrder));
            Assert.That(fetched.ProgressionsConfig.Transits.Factors, Is.EqualTo(expected));
            Assert.That(fetched.ProgressionsConfig.ProgressiveCalendar.RadixFactors, Is.EqualTo(expected));
        }
    }

    [Test]
    public async Task Update_PersistsLanguage()
    {
        var config = await _repo.AddAsync("Test");
        config.Language = "nl";
        await _repo.UpdateAsync(config);

        var fetched = (await _repo.FetchAllAsync()).First();
        Assert.That(fetched.Language, Is.EqualTo("nl"));
    }

    // â”€â”€ SetActive â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Test]
    public async Task SetActive_DeactivatesOthers()
    {
        var first  = await _repo.AddAsync("First");
        var second = await _repo.AddAsync("Second");

        await _repo.SetActiveAsync(second.Id);

        var all = await _repo.FetchAllAsync();
        Assert.That(all.First(c => c.Id == first.Id).IsActive,  Is.False);
        Assert.That(all.First(c => c.Id == second.Id).IsActive, Is.True);
    }

    // â”€â”€ Delete â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Test]
    public async Task Delete_OnlyConfig_ThrowsInvalidOperation()
    {
        var config = await _repo.AddAsync("Only");
        Assert.ThrowsAsync<InvalidOperationException>(
            () => _repo.DeleteAsync(config.Id));
    }

    [Test]
    public async Task Delete_ActiveConfig_ThrowsInvalidOperation()
    {
        var active  = await _repo.AddAsync("Active");   // IsActive = true (first)
        await _repo.AddAsync("Passive");                // second, IsActive = false
        Assert.ThrowsAsync<InvalidOperationException>(
            () => _repo.DeleteAsync(active.Id));
    }

    [Test]
    public async Task Delete_InactiveConfig_RemovesIt()
    {
        await _repo.AddAsync("Active");
        var passive = await _repo.AddAsync("Passive");

        await _repo.DeleteAsync(passive.Id);

        var all = await _repo.FetchAllAsync();
        Assert.That(all.Count,   Is.EqualTo(1));
        Assert.That(all[0].Name, Is.EqualTo("Active"));
    }

    // Standard configuration

    [Test]
    public async Task AddStandard_IsActiveAndStandard()
    {
        await _repo.AddStandardAsync("Standaard");

        var all = await _repo.FetchAllAsync();
        Assert.That(all.Count,         Is.EqualTo(1));
        Assert.That(all[0].IsStandard, Is.True);
        Assert.That(all[0].IsActive,   Is.True);
    }

    [Test]
    public async Task Delete_StandardConfig_ThrowsInvalidOperation()
    {
        var standard = await _repo.AddStandardAsync("Standaard");
        var other    = await _repo.AddAsync("Other");
        await _repo.SetActiveAsync(other.Id);

        Assert.ThrowsAsync<InvalidOperationException>(
            () => _repo.DeleteAsync(standard.Id));
    }

    [Test]
    public async Task Delete_ActiveConfig_WithStandard_MakesStandardActive()
    {
        var standard = await _repo.AddStandardAsync("Standaard");
        var other    = await _repo.AddAsync("Other");
        await _repo.SetActiveAsync(other.Id);

        await _repo.DeleteAsync(other.Id);

        var all = await _repo.FetchAllAsync();
        Assert.That(all.Count,       Is.EqualTo(1));
        Assert.That(all[0].Id,       Is.EqualTo(standard.Id));
        Assert.That(all[0].IsActive, Is.True);
    }

    [Test]
    public async Task MarkStandardIfNeeded_MarksConfigWithStandardName()
    {
        await _repo.AddAsync("Default");
        await _repo.AddAsync("Mine");

        await _repo.MarkStandardIfNeededAsync(["Default", "Standaard", "Standard"]);

        var all = await _repo.FetchAllAsync();
        Assert.That(all.Single(c => c.Name == "Default").IsStandard, Is.True);
        Assert.That(all.Single(c => c.Name == "Mine").IsStandard,    Is.False);
    }

    [Test]
    public async Task MarkStandardIfNeeded_KeepsExistingStandard()
    {
        await _repo.AddStandardAsync("Standaard");
        await _repo.AddAsync("Default");

        await _repo.MarkStandardIfNeededAsync(["Default", "Standaard", "Standard"]);

        var all = await _repo.FetchAllAsync();
        Assert.That(all.Count(c => c.IsStandard), Is.EqualTo(1));
        Assert.That(all.Single(c => c.IsStandard).Name, Is.EqualTo("Standaard"));
    }
}

// â”€â”€ Test helpers â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

/// <summary>
/// In-memory SQLite factory using a named shared-cache database so that multiple
/// short-lived connections all see the same data.
/// </summary>
internal sealed class InMemoryDbConnectionFactory : IDbConnectionFactory, IDisposable
{
    private readonly string _connectionString;
    // Keep one connection open to prevent the in-memory DB from being destroyed.
    private readonly SqliteConnection _keepAlive;

    public InMemoryDbConnectionFactory()
    {
        var name = Guid.NewGuid().ToString("N");
        _connectionString = $"Data Source={name};Mode=Memory;Cache=Shared";
        _keepAlive = new SqliteConnection(_connectionString);
        _keepAlive.Open();
    }

    public SqliteConnection Create()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        return conn;
    }

    public void Dispose() => _keepAlive.Dispose();
}
