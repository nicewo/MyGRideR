using MYG.RideR.Application.Groups;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.UnitTests.Groups;

public class GroupScreenTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 1, 12, 0, 0, TimeSpan.Zero);

    private static GroupRideSnapshot Snapshot(
        GroupStatus status,
        bool sharing = false,
        GroupProblem problem = GroupProblem.None,
        params GroupMember[] members) =>
        new(status, problem, "K7M4P2QX", Now.AddHours(2), sharing, members);

    private static GroupScreen Screen(
        GroupRideSnapshot snapshot, GroupProblem action = GroupProblem.None, LocationSample? self = null) =>
        GroupScreen.From(snapshot, action, self, Now, TimeZoneInfo.Utc);

    private static GroupMember Member(double? ageSeconds, bool sharing = true, bool connected = true) =>
        new(
            Guid.NewGuid(), "Ali", 2,
            ageSeconds is { } age ? new LocationSample(39.01, 29.0, Now.AddSeconds(-age)) : null,
            Now, sharing, connected);

    [Theory]
    [InlineData(GroupStatus.Off, GroupScreenMode.Setup)]
    [InlineData(GroupStatus.Ended, GroupScreenMode.Setup)]
    [InlineData(GroupStatus.Connecting, GroupScreenMode.Connecting)]
    [InlineData(GroupStatus.Connected, GroupScreenMode.InGroup)]
    [InlineData(GroupStatus.Reconnecting, GroupScreenMode.InGroup)]
    public void Mode_follows_status(GroupStatus status, GroupScreenMode mode) =>
        Assert.Equal(mode, Screen(Snapshot(status)).Mode);

    [Fact]
    public void In_group_shows_code_end_time_and_one_sharing_button()
    {
        var idle = Screen(Snapshot(GroupStatus.Connected));
        Assert.Equal("K7M4-P2QX", idle.CodeText);
        Assert.Equal("Bitiş saati: 14:00", idle.EndText);
        Assert.True(idle.CanStartSharing);
        Assert.False(idle.CanStopSharing);
        Assert.Equal("Konumun paylaşılmıyor", idle.SharingText);

        var sharing = Screen(Snapshot(GroupStatus.Connected, sharing: true));
        Assert.False(sharing.CanStartSharing);
        Assert.True(sharing.CanStopSharing);
        Assert.Equal("Konumun grupla paylaşılıyor", sharing.SharingText);
    }

    [Fact]
    public void Setup_hides_group_details()
    {
        var screen = Screen(Snapshot(GroupStatus.Off));
        Assert.Empty(screen.CodeText);
        Assert.Empty(screen.EndText);
        Assert.Empty(screen.Members);
        Assert.False(screen.CanStartSharing);
        Assert.False(screen.CanStopSharing);
        Assert.Empty(screen.Message);
    }

    [Fact]
    public void Quota_and_end_reasons_are_shown_as_plain_text()
    {
        var ended = Screen(Snapshot(GroupStatus.Ended, problem: GroupProblem.Unavailable));
        Assert.Equal(
            "Grup sürüşü bugünlük kapasiteye ulaştı ya da kapalı. Gösterge ve kayıt çalışmaya devam eder.",
            ended.Message);

        var action = Screen(Snapshot(GroupStatus.Off), GroupProblem.InvalidCode);
        Assert.Equal("Davet kodu geçersiz.", action.Message);
    }

    [Fact]
    public void End_time_after_midnight_says_tomorrow() =>
        Assert.Equal(
            "Bitiş saati: yarın 00:05",
            GroupScreen.EndTimeText(Now.AddHours(12).AddMinutes(5), Now, TimeZoneInfo.Utc));

    [Fact]
    public void Share_text_has_the_formatted_code() =>
        Assert.Equal("MYG RideR grup kodum: K7M4-P2QX", GroupScreen.ShareText("K7M4P2QX"));

    [Theory]
    [InlineData("K7M4P2QX")]
    [InlineData("k7m4-p2qx")]
    [InlineData(" k7m4 p2qx ")]
    [InlineData("MYG RideR grup kodum: K7M4-P2QX")]
    [InlineData("grup kodu K7M4P2QX.")]
    [InlineData("selam, kod k7m4p2qx gel")]
    [InlineData("KOD: K7M4 P2QX")]
    public void Code_is_extracted_from_pasted_text(string text)
    {
        Assert.True(GroupScreen.TryExtractCode(text, out var code));
        Assert.Equal("K7M4P2QX", code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("K7M4-P2Q")]
    [InlineData("grup kodu yok")]
    [InlineData("sürüşe gelecek misin")]
    [InlineData("AK7M4P2QXB")]
    public void Text_without_a_code_gives_nothing(string? text) =>
        Assert.False(GroupScreen.TryExtractCode(text, out _));

    [Fact]
    public void Member_rows_show_age_distance_and_state()
    {
        var rows = Screen(
            Snapshot(
                GroupStatus.Connected,
                members:
                [
                    Member(40), Member(90), Member(300), Member(20, connected: false),
                    Member(null), Member(null, connected: false), Member(10, sharing: false)
                ]),
            self: new LocationSample(39.0, 29.0, Now)).Members;

        Assert.Equal(("40 sn önce", false), (rows[0].Status, rows[0].IsFaded));
        Assert.Equal("1,1 km", rows[0].Distance);
        Assert.Equal(("1 dk önce", true), (rows[1].Status, rows[1].IsFaded));
        Assert.Equal(("bağlantı yok · 5 dk önce", true), (rows[2].Status, rows[2].IsFaded));
        Assert.Equal(("bağlantı yok · 20 sn önce", true), (rows[3].Status, rows[3].IsFaded));
        Assert.Equal(("paylaşmıyor", false), (rows[4].Status, rows[4].IsFaded));
        Assert.Equal(("bağlantı yok", true), (rows[5].Status, rows[5].IsFaded));
        Assert.Equal("paylaşmıyor", rows[6].Status);
        Assert.Empty(rows[6].Distance);
    }

    [Fact]
    public void Distance_is_empty_without_own_position()
    {
        var rows = Screen(Snapshot(GroupStatus.Connected, members: Member(5))).Members;
        Assert.Empty(rows[0].Distance);
        Assert.Equal("şimdi", rows[0].Status);
    }
}
