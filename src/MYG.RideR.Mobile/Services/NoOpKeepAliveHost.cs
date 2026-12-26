using MYG.RideR.Application.Abstractions;

namespace MYG.RideR.Mobile.Services;

public sealed class NoOpKeepAliveHost : IKeepAliveHost
{
    public Task StartAsync(string notificationText, CancellationToken ct = default) => Task.CompletedTask;

    public Task UpdateAsync(string notificationText, CancellationToken ct = default) => Task.CompletedTask;

    public Task StopAsync(CancellationToken ct = default) => Task.CompletedTask;
}
