namespace MYG.RideR.Application.Groups;

public sealed record GroupPosition(
    double Latitude,
    double Longitude,
    double? SpeedMetersPerSecond = null,
    double? CourseDegrees = null);

public sealed record GroupWelcomeMember(
    Guid Id,
    string Nickname,
    int Color,
    GroupPosition? Position = null,
    TimeSpan PositionAge = default);

public enum GroupError
{
    Unknown,
    Full,
    NotFound,
    Expired,
    Disabled,
    Version,
    Bad,
    IdTaken
}

/// <summary>A validated relay-to-client message.</summary>
public abstract record GroupServerMessage;

public sealed record GroupWelcome(DateTimeOffset ExpiresAt, IReadOnlyList<GroupWelcomeMember> Members) : GroupServerMessage;

public sealed record GroupJoined(Guid Id, string Nickname, int Color) : GroupServerMessage;

public sealed record GroupMoved(Guid Id, GroupPosition Position) : GroupServerMessage;

public sealed record GroupStopped(Guid Id) : GroupServerMessage;

public sealed record GroupLeft(Guid Id) : GroupServerMessage;

public sealed record GroupOffline(Guid Id) : GroupServerMessage;

public sealed record GroupEnded : GroupServerMessage;

public sealed record GroupFailed(GroupError Error) : GroupServerMessage;
