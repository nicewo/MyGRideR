using MYG.RideR.Core.Domain;

namespace MYG.RideR.Application.Groups;

/// <summary>
/// The other riders, in the order they were first seen. Not thread safe: apply messages from one thread.
/// </summary>
public sealed class GroupMemberList(TimeProvider timeProvider)
{
    private const int MaxOthers = GroupLimits.MaxMembers - 1;

    private readonly List<GroupMember> _members = [];

    public IReadOnlyList<GroupMember> Members => _members;

    public void Clear() => _members.Clear();

    public void Apply(GroupServerMessage message)
    {
        var now = timeProvider.GetUtcNow();
        switch (message)
        {
            case GroupWelcome welcome:
                ApplyWelcome(welcome, now);
                break;
            case GroupJoined join:
                var known = IndexOf(join.Id);
                if (known >= 0)
                    _members[known] = _members[known] with
                    {
                        Nickname = join.Nickname,
                        Color = join.Color,
                        LastSeen = now,
                        IsConnected = true
                    };
                else
                    Add(new GroupMember(join.Id, join.Nickname, join.Color, null, now));
                break;
            case GroupMoved moved:
                Update(moved.Id, m => m with
                {
                    LastLocation = ToSample(moved.Position, now),
                    LastSeen = now,
                    IsSharing = true,
                    IsConnected = true
                });
                break;
            case GroupStopped stopped:
                Update(stopped.Id, m => m with { LastLocation = null, LastSeen = now, IsSharing = false, IsConnected = true });
                break;
            case GroupOffline off:
                Update(off.Id, m => m with { IsConnected = false });
                break;
            case GroupLeft left:
                _members.RemoveAll(m => m.Id == left.Id);
                break;
        }
    }

    // The relay lists only connected members. Whoever is missing may still come back, so keeps the
    // last position. A listed member without a position has none on the relay (it may have stopped).
    private void ApplyWelcome(GroupWelcome welcome, DateTimeOffset now)
    {
        for (var i = 0; i < _members.Count; i++)
        {
            if (welcome.Members.All(w => w.Id != _members[i].Id))
                _members[i] = _members[i] with { IsConnected = false };
        }

        foreach (var w in welcome.Members)
        {
            var location = w.Position is null ? null : ToSample(w.Position, now - w.PositionAge);
            var index = IndexOf(w.Id);
            var member = new GroupMember(
                w.Id, w.Nickname, w.Color, location, now,
                IsSharing: location is not null || index < 0 || _members[index].IsSharing);

            if (index >= 0)
                _members[index] = member;
            else
                Add(member);
        }
    }

    // A full list makes room by dropping the longest-absent member (left while we were offline).
    private void Add(GroupMember member)
    {
        if (_members.Count >= MaxOthers)
        {
            var gone = _members.Where(m => !m.IsConnected).MinBy(m => m.LastSeen);
            if (gone is null)
                return;
            _members.Remove(gone);
        }

        _members.Add(member);
    }

    private void Update(Guid id, Func<GroupMember, GroupMember> change)
    {
        var index = IndexOf(id);
        if (index >= 0)
            _members[index] = change(_members[index]);
    }

    private int IndexOf(Guid id) => _members.FindIndex(m => m.Id == id);

    private static LocationSample ToSample(GroupPosition p, DateTimeOffset at) => new(
        p.Latitude, p.Longitude, at, p.SpeedMetersPerSecond, courseDegrees: p.CourseDegrees);
}
