namespace MYG.RideR.Application.Abstractions;

/// <summary>Keeps location alive with the screen off while the position is shared with a group.</summary>
public interface IGroupKeepAlive
{
    /// <summary>Call only after a user action, while the app is in front. Throws if it cannot start.</summary>
    Task StartAsync(CancellationToken ct = default);

    Task StopAsync(CancellationToken ct = default);
}
