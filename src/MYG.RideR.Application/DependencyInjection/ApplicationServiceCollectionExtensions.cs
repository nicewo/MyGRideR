using Microsoft.Extensions.DependencyInjection;
using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.Location;
using MYG.RideR.Application.Trips;

namespace MYG.RideR.Application.DependencyInjection;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ILiveLocationFeed, LiveLocationFeed>();
        services.AddSingleton<KeepAlive.KeepAliveCoordinator>();
        services.AddSingleton<IRecordingKeepAlive>(sp => sp.GetRequiredService<KeepAlive.KeepAliveCoordinator>());
        services.AddSingleton<IGroupKeepAlive>(sp => sp.GetRequiredService<KeepAlive.KeepAliveCoordinator>());
        services.AddSingleton<ITripRecorder, TripRecorder>();
        services.AddSingleton<TripDeleter>();
        services.AddSingleton<Groups.GroupRelayOptions>();
        services.AddSingleton<IGroupRideService, Groups.GroupRideService>();
        return services;
    }
}
