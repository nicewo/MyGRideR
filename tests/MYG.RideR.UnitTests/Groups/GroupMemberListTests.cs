using MYG.RideR.Application.Groups;

namespace MYG.RideR.UnitTests.Groups;

public sealed class GroupMemberListTests
{
    private static readonly GroupPosition Position = new(39.4, 29.9, 10, 90);

    private readonly ManualTimeProvider _time = new();
    private readonly GroupMemberList _list;
    private readonly Guid _a = Guid.NewGuid();
    private readonly Guid _b = Guid.NewGuid();

    public GroupMemberListTests() => _list = new GroupMemberList(_time);

    private static GroupWelcome Welcome(params GroupWelcomeMember[] members) =>
        new(DateTimeOffset.UnixEpoch, members);

    [Fact]
    public void Welcome_SubtractsReportedAge()
    {
        _list.Apply(Welcome(new GroupWelcomeMember(_a, "Ali", 1, Position, TimeSpan.FromSeconds(20))));

        var member = Assert.Single(_list.Members);
        Assert.Equal(_time.GetUtcNow().AddSeconds(-20), member.LastLocation!.Timestamp);
        Assert.True(member.IsConnected);
        Assert.True(member.IsSharing);
    }

    [Fact]
    public void Off_KeepsLastPosition()
    {
        _list.Apply(new GroupJoined(_a, "Ali", 1));
        _list.Apply(new GroupMoved(_a, Position));
        var sentAt = _time.GetUtcNow();
        _time.Advance(60);

        _list.Apply(new GroupOffline(_a));

        var member = Assert.Single(_list.Members);
        Assert.False(member.IsConnected);
        Assert.Equal(sentAt, member.LastLocation!.Timestamp);
    }

    [Fact]
    public void Stop_RemovesPosition_AndLeftRemovesMember()
    {
        _list.Apply(new GroupJoined(_a, "Ali", 1));
        _list.Apply(new GroupMoved(_a, Position));

        _list.Apply(new GroupStopped(_a));
        Assert.Null(_list.Members[0].LastLocation);
        Assert.False(_list.Members[0].IsSharing);

        _list.Apply(new GroupLeft(_a));
        Assert.Empty(_list.Members);
    }

    [Fact]
    public void WelcomeAfterReconnect_KeepsAbsentMemberAndOrder()
    {
        _list.Apply(new GroupJoined(_a, "Ali", 1));
        _list.Apply(new GroupMoved(_a, Position));
        _list.Apply(new GroupJoined(_b, "Veli", 2));
        var c = Guid.NewGuid();

        _list.Apply(Welcome(
            new GroupWelcomeMember(c, "Can", 3),
            new GroupWelcomeMember(_b, "Veli2", 4, Position)));

        Assert.Equal([_a, _b, c], _list.Members.Select(m => m.Id));
        Assert.False(_list.Members[0].IsConnected);
        Assert.NotNull(_list.Members[0].LastLocation);
        Assert.Equal("Veli2", _list.Members[1].Nickname);
        Assert.NotNull(_list.Members[1].LastLocation);
    }

    [Fact]
    public void Rejoin_KeepsPositionAndPlace()
    {
        _list.Apply(new GroupJoined(_a, "Ali", 1));
        _list.Apply(new GroupJoined(_b, "Veli", 2));
        _list.Apply(new GroupMoved(_a, Position));
        _list.Apply(new GroupOffline(_a));

        _list.Apply(new GroupJoined(_a, "Ali", 1));

        Assert.Equal([_a, _b], _list.Members.Select(m => m.Id));
        Assert.True(_list.Members[0].IsConnected);
        Assert.NotNull(_list.Members[0].LastLocation);
    }

    [Fact]
    public void UnknownMember_IsIgnored()
    {
        _list.Apply(new GroupMoved(_a, Position));
        _list.Apply(new GroupOffline(_a));

        Assert.Empty(_list.Members);
    }

    [Fact]
    public void FullList_DropsOnlyAbsentMembers()
    {
        var ids = Enumerable.Range(0, 7).Select(_ => Guid.NewGuid()).ToArray();
        foreach (var id in ids)
            _list.Apply(new GroupJoined(id, "x", 0));

        _list.Apply(new GroupJoined(_a, "Ali", 1));
        Assert.DoesNotContain(_list.Members, m => m.Id == _a);

        _list.Apply(new GroupOffline(ids[3]));
        _list.Apply(new GroupJoined(_a, "Ali", 1));
        Assert.Equal(7, _list.Members.Count);
        Assert.Contains(_list.Members, m => m.Id == _a);
        Assert.DoesNotContain(_list.Members, m => m.Id == ids[3]);
    }
}
