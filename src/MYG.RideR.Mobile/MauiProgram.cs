using SkiaSharp.Views.Maui.Controls.Hosting;
using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.DependencyInjection;
using MYG.RideR.Application.Groups;
using MYG.RideR.Infrastructure.DependencyInjection;
using MYG.RideR.Infrastructure.Maps;
using MYG.RideR.Infrastructure.Navigation;
using MYG.RideR.Application.Navigation;
using MYG.RideR.Mobile.Controls;
using MYG.RideR.Mobile.Interfaces;
using MYG.RideR.Mobile.Services;
using MYG.RideR.Mobile.ViewModels;
using MYG.RideR.Mobile.Views;

namespace MYG.RideR.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            })
            .UseMauiCommunityToolkit()
            .UseSkiaSharp();

        var tileCache = new DiskTileCache(Path.Combine(FileSystem.CacheDirectory, "map-tiles"));
        MapStyles.TileClient = new HttpClient(
            new TileCacheHandler(tileCache, $"MYG-RideR/{AppInfo.VersionString}", new HttpClientHandler()));

        builder.Services
            .AddSingleton<IMapTileCache>(tileCache);

        builder.Services
            .AddSingleton<INavigationService>(_ => new OsmNavigationService(
                new HttpClient { Timeout = TimeSpan.FromSeconds(20) },
                $"MYG-RideR/{AppInfo.VersionString}",
                () => NavigationSettings.Servers))
            .AddSingleton<NavigationSession>()
            .AddTransient<RoutePlanner>()
            .AddSingleton<RouteGuide>()
            .AddSingleton<RouteGuidanceService>()
            .AddTransient<RouteSearchViewModel>()
            .AddTransient<RouteSearchPage>();

        builder.Services
            .AddApplicationServices()
            .AddInfrastructureServices(Path.Combine(FileSystem.AppDataDirectory, "myg-rider.db"))
            .AddSingleton<AppShell>()
            .AddTransient<DashboardViewModel>()
            .AddTransient<TripsViewModel>()
            .AddTransient<TripDetailViewModel>()
            .AddTransient<StatisticsViewModel>()
            .AddTransient<SettingsViewModel>()
            .AddTransient<GroupRideViewModel>()
            .AddTransient<GroupRidePage>()
            .AddTransient<DashboardCardsViewModel>()
            .AddTransient<DashboardCardsPage>()
            .AddTransient<DashboardPage>()
            .AddTransient<TripsPage>()
            .AddTransient<TripDetailPage>()
            .AddTransient<StatisticsPage>()
            .AddTransient<SettingsPage>()
            .AddSingleton<ICrashLog, CrashLogService>()
            .AddSingleton<IErrorReporter, ErrorReportService>()
            .AddSingleton<IClockService, ClockService>()
            .AddSingleton<SpeechService>()
            .AddSingleton<SpeedAlertService>();
#if ANDROID
        // Direct GPS provider, no distance filter (MAUI Geolocation registers minUpdateDistance=50 m).
        builder.Services.AddSingleton<ILocationService, MYG.RideR.Mobile.Platforms.Android.Services.AndroidLocationService>();
        builder.Services.AddSingleton<IApproximateLocationService, MYG.RideR.Mobile.Platforms.Android.Services.AndroidApproximateLocationService>();
#else
        builder.Services.AddSingleton<ILocationService, MauiLocationService>();
        builder.Services.AddSingleton<IApproximateLocationService, NoOpApproximateLocationService>();
#endif
#if ANDROID
        builder.Services.AddSingleton<ILocationAvailability, MYG.RideR.Mobile.Platforms.Android.Services.AndroidLocationAvailability>();
#else
        builder.Services.AddSingleton<ILocationAvailability, MauiLocationAvailability>();
#endif
#if ANDROID
        builder.Services.AddSingleton<IKeepAliveHost, MYG.RideR.Mobile.Platforms.Android.Services.AndroidKeepAliveHost>();
#else
        builder.Services.AddSingleton<IKeepAliveHost, NoOpKeepAliveHost>();
#endif
#if ANDROID
        builder.Services.AddSingleton<IBatteryOptimization, MYG.RideR.Mobile.Platforms.Android.Services.AndroidBatteryOptimization>();
#else
        builder.Services.AddSingleton<IBatteryOptimization, NoOpBatteryOptimization>();
#endif
#if ANDROID
        builder.Services.AddSingleton<IGnssStatusService, MYG.RideR.Mobile.Platforms.Android.Services.AndroidGnssStatusService>();
#else
        builder.Services.AddSingleton<IGnssStatusService, NoOpGnssStatusService>();
#endif
#if ANDROID && !DEBUG
        builder.Services.AddSingleton<IAppUpdater, MYG.RideR.Mobile.Platforms.Android.Services.AndroidAppUpdater>();
#else
        builder.Services.AddSingleton<IAppUpdater, NoOpAppUpdater>();
#endif
#if DEBUG
        builder.Logging.AddDebug();
#endif

        var app = builder.Build();
        app.Services.GetRequiredService<ICrashLog>().Install();
        app.Services.GetRequiredService<GroupRelayOptions>().Address = GroupRideSettings.Address;
        app.Services.GetRequiredService<SpeedAlertService>().Start();
        app.Services.GetRequiredService<RouteGuidanceService>().Start();
        return app;
    }
}
