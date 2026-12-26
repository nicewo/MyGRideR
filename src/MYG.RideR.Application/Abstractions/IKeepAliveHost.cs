namespace MYG.RideR.Application.Abstractions;

/// <summary>
/// Platform side of the keep-alive: one background service with one notification.
/// Only <see cref="KeepAlive.KeepAliveCoordinator"/> calls it.
/// </summary>
public interface IKeepAliveHost
{
    /// <summary>Throws when the service cannot be started; nothing is left running then.</summary>
    Task StartAsync(string notificationText, CancellationToken ct = default);

    /// <summary>Changes the notification text of the running service without starting it again.</summary>
    Task UpdateAsync(string notificationText, CancellationToken ct = default);

    Task StopAsync(CancellationToken ct = default);
}
