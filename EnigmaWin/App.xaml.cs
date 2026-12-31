// App.xaml.cs
// EnigmaApl is open source. For more information see se_license.html and License, both at the root of the application.
// Created by Jan Kampherbeek 2026.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using EnigmaWin.Sources.AppShell.Navigation;
using EnigmaWin.Sources.AppShell.State;
using EnigmaWin.Sources.Features.AstronCalc;
using EnigmaWin.Sources.Data.Db;
using EnigmaWin.Sources.Data.Event;
using EnigmaWin.Sources.Data.Horoscope;
using EnigmaWin.Sources.Data.UserConfiguration;
using EnigmaWin.Sources.Features.Periods.CyclesAstronomical.UI;
using EnigmaWin.Sources.Features.Periods.CyclesWaves.UI;
using EnigmaWin.Sources.Features.Periods.MonthlyEphemeris;
using EnigmaWin.Sources.Features.Periods.LongTimeEphemeris;
using EnigmaWin.Sources.Features.Periods.Eclipses;
using EnigmaWin.Sources.Features.Synastry;
using EnigmaWin.Sources.Features.Progressive;
using EnigmaWin.Sources.Features.Progressive.Events;
using EnigmaWin.Sources.Features.Progressive.AgePoint;
using EnigmaWin.Sources.Features.Progressive.AgePoint.UI;
using EnigmaWin.Sources.Features.Progressive.Solar.UI;
using EnigmaWin.Sources.Features.Progressive.PrimDir.UI;
using EnigmaWin.Sources.Features.Progressive.PreNatal.UI;
using EnigmaWin.Sources.Features.Progressive.ProgressiveCalendar.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.ZodiacDivisions.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.AltZodiacStart.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Enneagram.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.VSP.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.FixStars.UI;
using EnigmaWin.Sources.Features.Radix.RadixAnalysis.Parans.UI;
using EnigmaWin.Sources.Features.Progressive.LogTimeScale;
using EnigmaWin.Sources.Features.Progressive.LogTimeScale.UI;
using EnigmaWin.Sources.Features.Progressive.SymbolicDir.UI;
using EnigmaWin.Sources.Features.Progressive.TransitSecDir.UI;
using EnigmaWin.Sources.Features.Research.ResearchProjects.Persistency;
using EnigmaWin.Sources.Features.Settings;
using EnigmaWin.Sources.Features.Shared;
using EnigmaWin.Sources.Features.Shared.I18n.Rosetta;
using EnigmaWin.Sources.Features.Shared.UI;
using EnigmaWin.ViewModels;
using EnigmaWin.Views;
using Microsoft.Extensions.DependencyInjection;

namespace EnigmaWin;

public partial class App : Application
{
    public IServiceProvider Services { get; private set; } = null!;

    protected override void OnExit(ExitEventArgs e)
    {
        Serilog.Log.CloseAndFlush();
        base.OnExit(e);
    }

    /// <summary>Names of the standard configuration in all supported languages (see view.configedit.default.configname).
    /// Used to recognize the standard configuration in databases created before the standard flag existed.</summary>
    private static readonly string[] StandardConfigNames = ["Default", "Standaard", "Standard"];

    /// <summary>Like the Apple version: creates the standard configuration in an empty database, marks it in an
    /// existing database, and returns the active configuration.</summary>
    private static Sources.Features.Config.UserConfiguration EnsureStandardAndActiveConfig(IUserConfigurationRepository repo, IRosetta rosetta)
    {
        var all = repo.FetchAllAsync().GetAwaiter().GetResult();
        if (all.Count == 0)
            return repo.AddStandardAsync(rosetta.GetText(RbFile.ConfigEdit, "view.configedit.default.configname"))
                       .GetAwaiter().GetResult();

        repo.MarkStandardIfNeededAsync(StandardConfigNames).GetAwaiter().GetResult();
        var active = repo.FetchActiveAsync().GetAwaiter().GetResult();
        if (active is not null) return active;

        all = repo.FetchAllAsync().GetAwaiter().GetResult();
        var fallback = all.FirstOrDefault(c => c.IsStandard) ?? all[0];
        repo.SetActiveAsync(fallback.Id).GetAwaiter().GetResult();
        fallback.IsActive = true;
        return fallback;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        SoftwareRenderedDialogs.Register();

        AppLogging.Configure(FileLocations.Current.LogFolder);

        var ephePath = ResolveEphemerisPath();
        try
        {
            SEWrapper.SeInitializer(ephePath);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Swiss Ephemeris initialization failed for path '{ephePath}'.", ex);
        }

        Services = ConfigureServices();
        Services.GetRequiredService<DatabaseInitializer>().Initialize();

        // The language must be set before the standard configuration is created: its name is localized.
        var rosetta = Services.GetRequiredService<IRosetta>();
        rosetta.SetLanguage(AppLanguage.Resolve(FileLocations.Current.Language));

        var configContext = Services.GetRequiredService<IConfigContext>();
        var configRepo    = Services.GetRequiredService<IUserConfigurationRepository>();

        var activeConfig = EnsureStandardAndActiveConfig(configRepo, rosetta);

        configContext.ActiveConfig = activeConfig;

        try
        {
            FileLocations.Current.MigrateHomeLocation(activeConfig.CalculationConfig);
        }
        catch (IOException ex)
        {
            Serilog.Log.Warning(ex, "Could not take over the home location from the configuration");
        }

        // Like the Apple version: recalculate the open charts when the calculation settings or factors change.
        var sessionCharts = Services.GetRequiredService<IChartSession>();
        configContext.CalculationSettingsChanged += (_, _) =>
        {
            try
            {
                var active = configContext.ActiveConfig;
                sessionCharts.RecalculateAll(ConfigContext.UsedFactors(active), active.CalculationConfig);
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Could not recalculate the session charts after a configuration change");
            }
        };

        Exit += (_, _) => SEWrapper.CloseEphemeris();

        var mainWindowViewModel = Services.GetRequiredService<MainWindowViewModel>();
        var mainWindow = new MainWindow
        {
            DataContext = mainWindowViewModel
        };
        mainWindow.Show();

        // The location lookup can take a while (up to the timeout in LocationService), so the startup chart
        // is added after the window is shown instead of blocking startup.
        _ = AddStartupChartAsync(mainWindowViewModel, configContext, rosetta);
    }

    private async Task AddStartupChartAsync(MainWindowViewModel mainWindowViewModel, IConfigContext configContext, IRosetta rosetta)
    {
        try
        {
            var builder = Services.GetRequiredService<StartupChartBuilder>();
            var chartSession = Services.GetRequiredService<IChartSession>();
            if (await builder.AddIfNeededAsync(chartSession, configContext, rosetta))
                mainWindowViewModel.OnStartupChartAdded();
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Startup chart: could not calculate the chart for the current moment");
        }
    }

    private static string ResolveEphemerisPath()
    {
   //     var hardcodedPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "se"));
        var path = Path.Combine(AppContext.BaseDirectory, "se");
        if (!Directory.Exists(path))
        {
            throw new InvalidOperationException(
                $"Swiss Ephemeris folder not found at path: '{path}'.");
        }

        var hasKnownFile =
            File.Exists(Path.Combine(path, "de431.eph")) ||
            File.Exists(Path.Combine(path, "seasnam.txt")) ||
            Directory.EnumerateFiles(path, "*.se1").Any();

        if (!hasKnownFile)
        {
            throw new InvalidOperationException(
                $"Swiss Ephemeris files not found in folder: '{path}'.");
        }

        return path;
    }

    private static IServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();

        services.AddSingleton<IRosetta, Rosetta>();
        services.AddSingleton<IUnsavedChangesGuard, UnsavedChangesGuard>();
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IRouteViewModelFactory, RouteViewModelFactory>();
        services.AddSingleton<IChartSession, ChartSession>();
        services.AddSingleton<IConfigContext, ConfigContext>();
        services.AddSingleton<MainWindowViewModel>();
        services.AddSingleton<ILocationProvider, LocationService>();
        services.AddSingleton<StartupChartBuilder>(sp => new StartupChartBuilder(sp.GetRequiredService<ILocationProvider>()));

        services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();
        services.AddSingleton<DatabaseInitializer>();
        services.AddSingleton<IHoroscopeRepository, HoroscopeRepository>();
        services.AddSingleton<IEventRepository, EventRepository>();
        services.AddSingleton<IUserConfigurationRepository, UserConfigurationRepository>();
        services.AddSingleton<IResearchProjectRepository, ResearchProjectRepository>();
        services.AddSingleton<EventsOrchestrator>();
        services.AddSingleton<IProgressiveSession, ProgressiveSession>();
        services.AddSingleton<ProgressiveOrchestrator>();
        services.AddSingleton<TransitViewModel>();
        services.AddSingleton<SecondaryViewModel>();
        services.AddSingleton<SymbolicViewModel>();
        services.AddSingleton<LogTimeScaleOrchestrator>();
        services.AddSingleton<LogTimeScaleViewModel>();
        services.AddSingleton<AgePointOrchestrator>();
        services.AddSingleton<AgePointViewModel>();
        services.AddSingleton<SolarViewModel>();
        services.AddSingleton<PrimDirViewModel>();
        services.AddSingleton<PreNatalViewModel>();
        services.AddSingleton<ProgressiveCalendarViewModel>();
        services.AddSingleton<ZodiacDivisionsViewModel>();
        services.AddSingleton<AltZodiacStartViewModel>();
        services.AddSingleton<EnneagramViewModel>();
        services.AddSingleton<VspViewModel>();
        services.AddSingleton<FixStarsViewModel>();
        services.AddSingleton<EnigmaWin.Sources.Features.Radix.RadixAnalysis.HarmonicOrbs.UI.HarmonicOrbsViewModel>();
        services.AddSingleton<EnigmaWin.Sources.Features.Radix.RadixAnalysis.Lots.UI.LotsViewModel>();
        services.AddSingleton<ParansViewModel>();
        services.AddSingleton<AstronomicalCyclesModel>();
        services.AddSingleton<WavesModel>();
        services.AddSingleton<MonthlyEphemerisModel>();
        services.AddSingleton<LongTimeEphemerisModel>();
        services.AddSingleton<EclipsesModel>();
        services.AddSingleton<SynastryModel>();

        return services.BuildServiceProvider();
    }
}
