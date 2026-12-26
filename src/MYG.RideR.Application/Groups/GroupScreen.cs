using System.Text.RegularExpressions;
using MYG.RideR.Application.Navigation;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.Application.Groups;

public enum GroupScreenMode
{
    Setup,
    Connecting,
    InGroup
}

/// <param name="Distance">Empty when either position is unknown.</param>
/// <param name="IsFaded">The position is old or the rider is not connected.</param>
public sealed record GroupMemberRow(
    Guid Id, int Color, string Name, string Distance, string Status, bool IsFaded);

/// <summary>What the group page shows for one snapshot: texts and which parts are visible.</summary>
public sealed record GroupScreen(
    GroupScreenMode Mode,
    string Message,
    string CodeText,
    string EndText,
    string SharingText,
    bool CanStartSharing,
    bool CanStopSharing,
    IReadOnlyList<GroupMemberRow> Members)
{
    public const string ConsentTitle = "Konum paylaşımı";

    public const string ConsentText =
        "Konumun gruptaki kişilere canlı gider. Kodu bilen herkes gruba girebilir. "
        + "Konum sunucuda saklanmaz ama iletilirken röleden geçer. İstediğin an durdurabilirsin.";

    // Separated by a hyphen, a single space or nothing; never cut out of a longer word.
    private static readonly Regex CodeCandidate = new(
        @"(?<![\p{L}\p{Nd}])(?=([A-Za-z0-9]{4}[- ]?[A-Za-z0-9]{4})(?![\p{L}\p{Nd}]))",
        RegexOptions.CultureInvariant);

    public static GroupScreen From(
        GroupRideSnapshot snapshot,
        GroupProblem actionProblem,
        LocationSample? self,
        DateTimeOffset now,
        TimeZoneInfo zone)
    {
        var mode = snapshot.Status switch
        {
            GroupStatus.Connecting => GroupScreenMode.Connecting,
            GroupStatus.Connected or GroupStatus.Reconnecting => GroupScreenMode.InGroup,
            _ => GroupScreenMode.Setup
        };
        var problem = actionProblem == GroupProblem.None && snapshot.Status == GroupStatus.Ended
            ? snapshot.Problem
            : actionProblem;
        var inGroup = mode == GroupScreenMode.InGroup;

        var sharingText = string.Empty;
        if (inGroup)
        {
            sharingText = snapshot.Status == GroupStatus.Reconnecting ? "Yeniden bağlanılıyor…"
                : snapshot.IsSharing ? "Konumun grupla paylaşılıyor"
                : "Konumun paylaşılmıyor";
        }

        return new GroupScreen(
            mode,
            GroupProblemText.For(problem),
            inGroup && snapshot.Code is { } code ? GroupCode.Format(code) : string.Empty,
            inGroup && snapshot.ExpiresAt is { } end ? EndTimeText(end, now, zone) : string.Empty,
            sharingText,
            inGroup && !snapshot.IsSharing,
            inGroup && snapshot.IsSharing,
            inGroup ? snapshot.Members.Select(m => Row(m, self, now)).ToArray() : []);
    }

    public static string ShareText(string code) => $"MYG RideR grup kodum: {GroupCode.Format(code)}";

    public static string EndTimeText(DateTimeOffset end, DateTimeOffset now, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTime(end, zone);
        var day = local.Date > TimeZoneInfo.ConvertTime(now, zone).Date ? "yarın " : string.Empty;
        return $"Bitiş saati: {day}{local.Hour:00}:{local.Minute:00}";
    }

    /// <summary>Finds the invite code in typed or pasted text, such as a shared message.</summary>
    public static bool TryExtractCode(string? text, out string code)
    {
        if (GroupCode.TryNormalize(text, out code))
            return true;

        var candidates = CodeCandidate.Matches(text ?? string.Empty)
            .Select(m => m.Groups[1].Value)
            .Where(c => GroupCode.TryNormalize(c, out _))
            .ToList();

        // The displayed form first, then what cannot be two ordinary words.
        var found = candidates.FirstOrDefault(c => c.Contains('-'))
            ?? candidates.FirstOrDefault(c =>
                !c.Any(char.IsLower) || (!c.Contains(' ') && c.Any(char.IsDigit)));

        return GroupCode.TryNormalize(found, out code);
    }

    private static GroupMemberRow Row(GroupMember member, LocationSample? self, DateTimeOffset now)
    {
        if (!member.IsSharing || member.LastLocation is not { } location)
        {
            var text = member.IsConnected ? "paylaşmıyor" : "bağlantı yok";
            return new GroupMemberRow(
                member.Id, member.Color, member.Nickname, string.Empty, text, !member.IsConnected);
        }

        var age = now - location.Timestamp;
        var freshness = GroupFreshness.StateFor(age);
        var lost = !member.IsConnected || freshness == GroupFreshnessState.Lost;

        return new GroupMemberRow(
            member.Id,
            member.Color,
            member.Nickname,
            self is null ? string.Empty : RouteText.Distance(self.DistanceMetersTo(location)),
            lost ? $"bağlantı yok · {GroupFreshness.AgeText(age)}" : GroupFreshness.AgeText(age),
            lost || freshness == GroupFreshnessState.Stale);
    }
}
