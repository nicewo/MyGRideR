using MYG.RideR.Application.Groups;

namespace MYG.RideR.Application.Abstractions;

/// <summary>Why the relay could not be reached. A null <paramref name="Error"/> means a network problem.</summary>
public sealed record GroupRelayFailure(GroupError? Error = null);

/// <summary><paramref name="Code"/> is null when the group could not be created.</summary>
public sealed record GroupCreateResult(string? Code, GroupRelayFailure? Failure = null);

/// <summary>
/// One relay connection at a time. No method throws for network errors; only cancellation by the
/// caller's token may surface. Events come from a background thread and handlers must not block.
/// </summary>
public interface IGroupRelayClient
{
    /// <summary>A text message of the current connection.</summary>
    event Action<string>? MessageReceived;

    /// <summary>The current connection ended without <see cref="CloseAsync"/>.</summary>
    event Action<GroupRelayFailure>? Disconnected;

    Task<GroupCreateResult> CreateAsync(CancellationToken cancellationToken = default);

    /// <summary>Replaces any earlier connection. Returns null when connected.</summary>
    Task<GroupRelayFailure?> ConnectAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>False when not sent. A broken connection is reported through <see cref="Disconnected"/>.</summary>
    Task<bool> SendAsync(string message, CancellationToken cancellationToken = default);

    /// <summary>After this returns, the closed connection raises no more events.</summary>
    Task CloseAsync();
}
