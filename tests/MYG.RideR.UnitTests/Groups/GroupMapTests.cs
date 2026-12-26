using MYG.RideR.Application.Groups;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.UnitTests.Groups;

public sealed class GroupMapTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);

    private static GroupMember Member(
        int ageSeconds, bool sharing = true, bool connected = true, string name = "Ali", bool located = true) =>
        new(
            Guid.NewGuid(), name, 1,
            located ? new LocationSample(39.01, 29.0, Now.AddSeconds(-ageSeconds), 12.5, courseDegrees: 90) : null,
            Now, sharing, connected);

    private static GroupRideSnapshot Snapshot(
        GroupStatus status = GroupStatus.Connected, bool sharing = false, params GroupMember[] members) =>
        new(status, GroupProblem.None, "K7M4P2QX", Now.AddHours(1), sharing, members);

    [Theory]
    [InlineData(45, true, GroupFreshnessState.Current)]
    [InlineData(46, true, GroupFreshnessState.Stale)]
    [InlineData(181, true, GroupFreshnessState.Lost)]
    [InlineData(1, false, GroupFreshnessState.Lost)]
    public void Markers_StateFollowsAgeAndConnection(int age, bool connected, GroupFreshnessState expected)
    {
        var marker = Assert.Single(GroupMap.Markers(
            Snapshot(members: Member(age, connected: connected)), Now));

        Assert.Equal(expected, marker.State);
        Assert.Equal(90, marker.CourseDegrees);
    }

    [Fact]
    public void Markers_SkipRidersWithoutSharedPosition()
    {
        var snapshot = Snapshot(members: [Member(1, sharing: false), Member(1, located: false)]);

        Assert.Empty(GroupMap.Markers(snapshot, Now));
    }

    [Theory]
    [InlineData(GroupStatus.Off)]
    [InlineData(GroupStatus.Connecting)]
    [InlineData(GroupStatus.Ended)]
    public void OutsideGroup_NothingIsShown(GroupStatus status)
    {
        var snapshot = Snapshot(status, members: Member(1));

        Assert.Empty(GroupMap.Markers(snapshot, Now));
        Assert.Null(GroupMap.BadgeText(snapshot, Now));
    }

    [Fact]
    public void Label_ShowsAgeOnlyWhenNotCurrent()
    {
        var markers = GroupMap.Markers(Snapshot(members: [Member(5), Member(130)]), Now);

        Assert.Equal("Ali", markers[0].Label);
        Assert.Equal("Ali · 2 dk önce", markers[1].Label);
    }

    [Fact]
    public void BadgeText_CountsRidersInTouchIncludingSelf()
    {
        var snapshot = Snapshot(
            sharing: true,
            members: [Member(5), Member(5, sharing: false), Member(100), Member(5, connected: false), Member(500)]);

        Assert.Equal("Grup 4/6 · paylaşım açık", GroupMap.BadgeText(snapshot, Now));
    }

    [Fact]
    public void BadgeText_Reconnecting()
    {
        Assert.Equal(
            "Grup yeniden bağlanıyor · paylaşım kapalı",
            GroupMap.BadgeText(Snapshot(GroupStatus.Reconnecting), Now));
    }

    [Fact]
    public void InfoText_NameDistanceSpeed()
    {
        var marker = GroupMap.Markers(Snapshot(members: Member(5)), Now)[0];
        var self = new LocationSample(39.0, 29.0, Now);

        Assert.Equal("Ali · 1,1 km · 45 km/sa", GroupMap.InfoText(marker, self));
    }

    [Fact]
    public void InfoText_WithoutOwnPositionAndOld_OmitsDistanceAndAddsAge()
    {
        var marker = GroupMap.Markers(Snapshot(members: Member(130)), Now)[0];

        Assert.Equal("Ali · 45 km/sa · 2 dk önce", GroupMap.InfoText(marker, null));
    }

    [Fact]
    public void Fit_NoPoints_Null() => Assert.Null(GroupMap.Fit([]));

    [Fact]
    public void Fit_ContainsAllPointsWithMargin()
    {
        var bounds = GroupMap.Fit([(39.0, 29.0), (39.1, 29.2)])!.Value;

        Assert.Equal(38.98, bounds.MinLatitude, 6);
        Assert.Equal(39.12, bounds.MaxLatitude, 6);
        Assert.Equal(28.96, bounds.MinLongitude, 6);
        Assert.Equal(29.24, bounds.MaxLongitude, 6);
    }

    [Fact]
    public void Fit_SinglePoint_KeepsMinimumArea()
    {
        var bounds = GroupMap.Fit([(39.0, 29.0)])!.Value;

        var height = new LocationSample(bounds.MinLatitude, 29, Now)
            .DistanceMetersTo(new LocationSample(bounds.MaxLatitude, 29, Now));
        var width = new LocationSample(39, bounds.MinLongitude, Now)
            .DistanceMetersTo(new LocationSample(39, bounds.MaxLongitude, Now));
        Assert.InRange(height, 290, 310);
        Assert.InRange(width, 290, 310);
    }

    [Fact]
    public void HitTest_PicksClosestWithinRadius()
    {
        var near = Guid.NewGuid();
        var far = Guid.NewGuid();
        (Guid, double, double)[] markers = [(far, 8, 0), (near, 3, 0)];

        Assert.Equal(near, GroupMap.HitTest(markers, 0, 0, 10));
        Assert.Null(GroupMap.HitTest(markers, 100, 0, 10));
    }
}
