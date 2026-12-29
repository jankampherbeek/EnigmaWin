// UserConfigurationRepository.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Dapper;
using EnigmaWin.Sources.Data.Db;
using EnigmaWin.Sources.Domain;
using EnigmaWin.Sources.Features.Config;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.FixStars;

namespace EnigmaWin.Sources.Data.UserConfiguration;

public sealed class UserConfigurationRepository(IDbConnectionFactory factory) : IUserConfigurationRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    // ── Public API ──────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<Features.Config.UserConfiguration>> FetchAllAsync()
    {
        using var conn = factory.Create();
        var rows = await conn.QueryAsync<UserConfigurationRow>(
            "SELECT * FROM UserConfiguration ORDER BY Name");
        return rows.Select(ToDomain).ToList();
    }

    public async Task<Features.Config.UserConfiguration?> FetchActiveAsync()
    {
        using var conn = factory.Create();
        var row = await conn.QuerySingleOrDefaultAsync<UserConfigurationRow>(
            "SELECT * FROM UserConfiguration WHERE IsActive = 1");
        return row is null ? null : ToDomain(row);
    }

    public async Task<Features.Config.UserConfiguration> AddAsync(
        string name,
        Features.Config.UserConfiguration? copyFrom = null)
    {
        var config = new Features.Config.UserConfiguration
        {
            Id                 = Guid.NewGuid(),
            Name               = name,
            IsActive           = false,
            Language           = copyFrom?.Language           ?? string.Empty,
            CalculationConfig  = copyFrom?.CalculationConfig  ?? CalculationConfig.Default,
            DisplayConfig      = copyFrom?.DisplayConfig      ?? DisplayConfig.Default,
            GlyphsConfig       = copyFrom?.GlyphsConfig       ?? GlyphsConfig.Default,
            FactorConfig       = copyFrom?.FactorConfig       ?? FactorConfig.Default,
            AspectConfig       = copyFrom?.AspectConfig       ?? AspectConfig.Default,
            OrbConfig          = copyFrom?.OrbConfig          ?? OrbConfig.Default,
            ProgressionsConfig = copyFrom?.ProgressionsConfig ?? ProgressionsConfig.Default
        };

        using var conn = factory.Create();
        using var tx = conn.BeginTransaction();

        var count = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM UserConfiguration", transaction: tx);

        if (count == 0)
            config.IsActive = true;

        await conn.ExecuteAsync(InsertSql, ToRow(config), tx);
        tx.Commit();
        return config;
    }

    public async Task<Features.Config.UserConfiguration> AddStandardAsync(string name)
    {
        var config = new Features.Config.UserConfiguration
        {
            Id         = Guid.NewGuid(),
            Name       = name,
            IsActive   = true,
            IsStandard = true
        };

        using var conn = factory.Create();
        using var tx = conn.BeginTransaction();
        await conn.ExecuteAsync("UPDATE UserConfiguration SET IsActive = 0", transaction: tx);
        await conn.ExecuteAsync(InsertSql, ToRow(config), tx);
        tx.Commit();
        return config;
    }

    public async Task MarkStandardIfNeededAsync(IReadOnlyCollection<string> standardNames)
    {
        using var conn = factory.Create();
        var hasStandard = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM UserConfiguration WHERE IsStandard = 1");
        if (hasStandard > 0) return;

        var names = await conn.QueryAsync<(string Id, string Name)>(
            "SELECT Id, Name FROM UserConfiguration ORDER BY Name");
        var standard = names.FirstOrDefault(n => standardNames.Contains(n.Name));
        if (standard.Id is null) return;

        await conn.ExecuteAsync(
            "UPDATE UserConfiguration SET IsStandard = 1 WHERE Id = @Id",
            new { standard.Id });
    }

    public async Task UpdateAsync(Features.Config.UserConfiguration config)
    {
        using var conn = factory.Create();
        await conn.ExecuteAsync(UpdateSql, ToRow(config));
    }

    public async Task SetActiveAsync(Guid id)
    {
        using var conn = factory.Create();
        using var tx = conn.BeginTransaction();
        await conn.ExecuteAsync(
            "UPDATE UserConfiguration SET IsActive = 0", transaction: tx);
        await conn.ExecuteAsync(
            "UPDATE UserConfiguration SET IsActive = 1 WHERE Id = @Id",
            new { Id = id.ToString() }, tx);
        tx.Commit();
    }

    public async Task DeleteAsync(Guid id)
    {
        using var conn = factory.Create();

        var isStandard = await conn.ExecuteScalarAsync<int>(
            "SELECT IsStandard FROM UserConfiguration WHERE Id = @Id",
            new { Id = id.ToString() });
        if (isStandard == 1)
            throw new InvalidOperationException(
                "Cannot delete the standard configuration.");

        var count = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM UserConfiguration");
        if (count <= 1)
            throw new InvalidOperationException(
                "Cannot delete the only remaining configuration.");

        var isActive = await conn.ExecuteScalarAsync<int>(
            "SELECT IsActive FROM UserConfiguration WHERE Id = @Id",
            new { Id = id.ToString() });
        string? standardId = null;
        if (isActive == 1)
        {
            // Like the Apple version: the standard configuration takes over as the active configuration.
            standardId = await conn.ExecuteScalarAsync<string?>(
                "SELECT Id FROM UserConfiguration WHERE IsStandard = 1 LIMIT 1");
            if (standardId is null)
                throw new InvalidOperationException(
                    "Cannot delete the active configuration when there is no standard configuration.");
        }

        using var tx = conn.BeginTransaction();
        if (standardId is not null)
            await conn.ExecuteAsync(
                "UPDATE UserConfiguration SET IsActive = 1 WHERE Id = @Id",
                new { Id = standardId }, tx);
        await conn.ExecuteAsync(
            "DELETE FROM UserConfiguration WHERE Id = @Id",
            new { Id = id.ToString() }, tx);
        tx.Commit();
    }

    // ── SQL strings ─────────────────────────────────────────────────────────

    private const string InsertSql = """
        INSERT INTO UserConfiguration
            (Id, Name, IsActive, IsStandard, Language,
             CalculationConfigJson, DisplayConfigJson, GlyphsConfigJson,
             FactorConfigJson, AspectConfigJson, OrbConfigJson, ProgressionsConfigJson,
             FixStarConfigJson)
        VALUES
            (@Id, @Name, @IsActive, @IsStandard, @Language,
             @CalculationConfigJson, @DisplayConfigJson, @GlyphsConfigJson,
             @FactorConfigJson, @AspectConfigJson, @OrbConfigJson, @ProgressionsConfigJson,
             @FixStarConfigJson)
        """;

    private const string UpdateSql = """
        UPDATE UserConfiguration SET
            Name                  = @Name,
            IsActive              = @IsActive,
            IsStandard            = @IsStandard,
            Language              = @Language,
            CalculationConfigJson = @CalculationConfigJson,
            DisplayConfigJson     = @DisplayConfigJson,
            GlyphsConfigJson      = @GlyphsConfigJson,
            FactorConfigJson      = @FactorConfigJson,
            AspectConfigJson      = @AspectConfigJson,
            OrbConfigJson         = @OrbConfigJson,
            ProgressionsConfigJson = @ProgressionsConfigJson,
            FixStarConfigJson     = @FixStarConfigJson
        WHERE Id = @Id
        """;

    // ── Mapping ──────────────────────────────────────────────────────────────

    private Features.Config.UserConfiguration ToDomain(UserConfigurationRow row) => new()
    {
        Id                 = Guid.Parse(row.Id),
        Name               = row.Name,
        IsActive           = row.IsActive == 1,
        IsStandard         = row.IsStandard == 1,
        Language           = row.Language,
        CalculationConfig  = Deserialize(row.CalculationConfigJson,  CalculationConfig.Default),
        DisplayConfig      = Deserialize(row.DisplayConfigJson,      DisplayConfig.Default),
        GlyphsConfig       = Deserialize(row.GlyphsConfigJson,       GlyphsConfig.Default),
        FactorConfig       = MergeFactorConfig(Deserialize(row.FactorConfigJson, FactorConfig.Default)),
        AspectConfig       = MergeAspectConfig(Deserialize(row.AspectConfigJson, AspectConfig.Default)),
        OrbConfig          = MergeOrbConfig(Deserialize(row.OrbConfigJson, OrbConfig.Default)),
        ProgressionsConfig = MergeProgressionsConfig(Deserialize(row.ProgressionsConfigJson, ProgressionsConfig.Default)),
        FixStarConfig      = MergeFixStarConfig(Deserialize(row.FixStarConfigJson, FixStarConfig.Default))
    };

    /// <summary>
    /// Fills in default Progressive Calendar settings for database rows saved before that feature
    /// was introduced — otherwise the deserialized <see cref="Features.Config.ProgressiveCalendarConfig"/>
    /// would have null factor/aspect lists (missing JSON properties fall back to default(T) for a
    /// record's constructor parameters), which would throw once the UI reads them.
    /// Factors that no longer exist (such as the former separate true lunar nodes) are removed.
    /// All lists of factors are put in the standard order; they may have been saved in another order.
    /// </summary>
    private static Features.Config.ProgressionsConfig MergeProgressionsConfig(Features.Config.ProgressionsConfig saved)
    {
        static IReadOnlyList<Factors> Ordered(IReadOnlyList<Factors> factors) =>
            factors is null ? factors! : factors.InStandardOrder();

        saved = saved with
        {
            PrimaryDirections = saved.PrimaryDirections with
            {
                Promissors    = Ordered(saved.PrimaryDirections.Promissors),
                Significators = Ordered(saved.PrimaryDirections.Significators)
            },
            Transits            = saved.Transits with { Factors = Ordered(saved.Transits.Factors) },
            SecondaryDirections = saved.SecondaryDirections with { Factors = Ordered(saved.SecondaryDirections.Factors) },
            SymbolicDirections  = saved.SymbolicDirections with { Factors = Ordered(saved.SymbolicDirections.Factors) }
        };

        if (saved.ProgressiveCalendar.TransitFactors is null)
            return saved with { ProgressiveCalendar = Features.Config.ProgressiveCalendarConfig.Default };

        static IReadOnlyList<Factors> Known(IReadOnlyList<Factors>? factors) =>
            (factors ?? []).Where(Enum.IsDefined).InStandardOrder();

        var cal = saved.ProgressiveCalendar;
        return saved with
        {
            ProgressiveCalendar = cal with
            {
                TransitFactors            = Known(cal.TransitFactors),
                SecondaryDirectionFactors = Known(cal.SecondaryDirectionFactors),
                SymbolicDirectionFactors  = Known(cal.SymbolicDirectionFactors),
                RadixFactors              = Known(cal.RadixFactors)
            }
        };
    }

    /// <summary>
    /// Replaces any zero-value midpoint dial orbs with the current defaults.
    /// This handles existing database rows that were saved before the three dial orbs were introduced.
    /// </summary>
    private static Features.Config.OrbConfig MergeOrbConfig(Features.Config.OrbConfig saved)
    {
        var def = OrbConfig.Default;
        return saved with
        {
            Midpoint360DialOrb = saved.Midpoint360DialOrb == 0.0 ? def.Midpoint360DialOrb : saved.Midpoint360DialOrb,
            Midpoint90DialOrb  = saved.Midpoint90DialOrb  == 0.0 ? def.Midpoint90DialOrb  : saved.Midpoint90DialOrb,
            Midpoint45DialOrb  = saved.Midpoint45DialOrb  == 0.0 ? def.Midpoint45DialOrb  : saved.Midpoint45DialOrb
        };
    }

    /// <summary>
    /// Ensures that all factors present in the current defaults are included.
    /// Factors missing from the saved config get the default settings.
    /// </summary>
    private static Features.Config.FactorConfig MergeFactorConfig(Features.Config.FactorConfig saved)
    {
        var savedMap = saved.Settings.ToDictionary(s => s.Factor);
        var merged = FactorConfig.DefaultSettings
            .Select(def => savedMap.TryGetValue(def.Factor, out var existing) ? existing : def)
            .ToList();
        return new Features.Config.FactorConfig(merged);
    }

    /// <summary>
    /// Ensures that all aspects present in the current defaults are included.
    /// Aspects missing from the saved config get the default settings.
    /// </summary>
    private static Features.Config.AspectConfig MergeAspectConfig(Features.Config.AspectConfig saved)
    {
        var savedMap = saved.Settings.ToDictionary(s => s.Aspect);
        var merged = AspectConfig.DefaultSettings
            .Select(def => savedMap.TryGetValue(def.Aspect, out var existing) ? existing : def)
            .ToList();
        return new Features.Config.AspectConfig(merged);
    }

    private static UserConfigurationRow ToRow(Features.Config.UserConfiguration c) => new()
    {
        Id                    = c.Id.ToString(),
        Name                  = c.Name,
        IsActive              = c.IsActive ? 1 : 0,
        IsStandard            = c.IsStandard ? 1 : 0,
        Language              = c.Language,
        CalculationConfigJson = Serialize(c.CalculationConfig),
        DisplayConfigJson     = Serialize(c.DisplayConfig),
        GlyphsConfigJson      = Serialize(c.GlyphsConfig),
        FactorConfigJson      = Serialize(c.FactorConfig),
        AspectConfigJson      = Serialize(c.AspectConfig),
        OrbConfigJson         = Serialize(c.OrbConfig),
        ProgressionsConfigJson = Serialize(c.ProgressionsConfig),
        FixStarConfigJson     = Serialize(c.FixStarConfig)
    };

    private static Features.Config.FixStarConfig MergeFixStarConfig(Features.Config.FixStarConfig saved)
    {
        if (saved.FixStarSettings.Count == 0)
            return FixStarConfig.Default;
        var savedMap = saved.FixStarSettings.ToDictionary(s => s.FixStar.Id);
        var merged = StarDefinitions.AllCases
            .Select(star => savedMap.TryGetValue(star.Id, out var existing)
                ? new FixStarSetting(star, existing.IsUsed)
                : new FixStarSetting(star, false))
            .ToList();
        return saved with { FixStarSettings = merged };
    }

    private static string Serialize<T>(T value) =>
        JsonSerializer.Serialize(value, JsonOptions);

    private T Deserialize<T>(string json, T fallback)
    {
        if (string.IsNullOrWhiteSpace(json)) return fallback;
        try   { return JsonSerializer.Deserialize<T>(json, JsonOptions) ?? fallback; }
        catch { return fallback; }
    }
}

/// <summary>Dapper DTO for the UserConfiguration table.</summary>
internal sealed class UserConfigurationRow
{
    public string Id                    { get; set; } = string.Empty;
    public string Name                  { get; set; } = string.Empty;
    public int    IsActive              { get; set; }
    public int    IsStandard            { get; set; }
    public string Language              { get; set; } = string.Empty;
    public string CalculationConfigJson { get; set; } = string.Empty;
    public string DisplayConfigJson     { get; set; } = string.Empty;
    public string GlyphsConfigJson      { get; set; } = string.Empty;
    public string FactorConfigJson      { get; set; } = string.Empty;
    public string AspectConfigJson      { get; set; } = string.Empty;
    public string OrbConfigJson         { get; set; } = string.Empty;
    public string ProgressionsConfigJson { get; set; } = string.Empty;
    public string FixStarConfigJson      { get; set; } = string.Empty;
}
