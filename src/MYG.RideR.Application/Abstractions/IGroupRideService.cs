using MYG.RideR.Application.Groups;

namespace MYG.RideR.Application.Abstractions;

/// <summary>Group ride session. No method throws for network, relay or location errors.</summary>
public interface IGroupRideService
{
    /// <summary>False when no relay address is set; the UI then shows nothing about groups.</summary>
    bool IsAvailable { get; }

    /// <summary>Immutable copy of the current state.</summary>
    GroupRideSnapshot Current { get; }

    /// <summary>Raised on any thread after <see cref="Current"/> changed.</summary>
    event Action? Changed;

    /// <summary>Creates a group and joins it. Returns <see cref="GroupProblem.None"/> on success.</summary>
    Task<GroupProblem> CreateAsync(string nickname, int color, CancellationToken cancellationToken = default);

    Task<GroupProblem> JoinAsync(string code, string nickname, int color, CancellationToken cancellationToken = default);

    Task<GroupProblem> StartSharingAsync(CancellationToken cancellationToken = default);

    Task StopSharingAsync();

    Task LeaveAsync();
}
