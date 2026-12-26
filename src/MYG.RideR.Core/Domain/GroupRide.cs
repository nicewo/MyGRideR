namespace MYG.RideR.Core.Domain;

/// <summary>Limits shared with the relay; see docs/GroupRide.md.</summary>
public static class GroupLimits
{
    public const int MaxMembers = 8;
    public const int MinNicknameLength = 1;
    public const int MaxNicknameLength = 20;
    public const int ColorCount = 8;
    public const int CodeLength = 8;
    public const int MaxClientMessageBytes = 512;
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(12);
}

/// <summary>Another rider in the group. Times are on this phone's clock.</summary>
/// <param name="LastLocation">Its timestamp is the arrival time minus the age reported by the relay.</param>
/// <param name="LastSeen">Last time the relay reported this member as present.</param>
public sealed record GroupMember(
    Guid Id,
    string Nickname,
    int Color,
    LocationSample? LastLocation,
    DateTimeOffset LastSeen,
    bool IsSharing = true,
    bool IsConnected = true);
