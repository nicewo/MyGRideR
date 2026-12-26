using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.Application.Groups;

/// <summary>
/// JSON conversion for docs/GroupRide.md. Never logs: messages carry positions and nicknames.
/// </summary>
public static class GroupProtocol
{
    public const int Version = 1;
    private const int CoordinateDecimals = 5;

    /// <summary>
    /// Removes control and text-direction characters and trims.
    /// Returns null when the result is not 1–20 characters long.
    /// </summary>
    public static string? CleanNickname(string? nickname)
    {
        if (nickname is null)
            return null;

        var builder = new StringBuilder(nickname.Length);
        foreach (var c in nickname)
        {
            if (!char.IsControl(c) && !IsDirectionOrLineBreak(c))
                builder.Append(c);
        }

        var cleaned = builder.ToString().Trim();
        return cleaned.Length is >= GroupLimits.MinNicknameLength and <= GroupLimits.MaxNicknameLength
            ? cleaned
            : null;
    }

    /// <summary>Returns null when the nickname, colour or an id is not acceptable.</summary>
    public static string? Hello(Guid id, Guid key, string nickname, int color)
    {
        var cleaned = CleanNickname(nickname);
        if (cleaned is null || !IsColor(color) || id == Guid.Empty || key == Guid.Empty)
            return null;

        return Write(new ClientDto
        {
            T = "hello",
            Id = id.ToString("D"),
            K = key.ToString("D"),
            N = cleaned,
            C = color
        });
    }

    public static string Location(LocationSample sample) => Write(new ClientDto
    {
        T = "loc",
        La = Math.Round(sample.Latitude, CoordinateDecimals),
        Lo = Math.Round(sample.Longitude, CoordinateDecimals),
        S = sample.SpeedMetersPerSecond is { } s && double.IsFinite(s) ? Math.Round(s, 1) : null,
        H = sample.CourseDegrees is { } h ? Math.Round(h, 1) : null
    });

    public static string Stop() => Write(new ClientDto { T = "stop" });

    public static string Bye() => Write(new ClientDto { T = "bye" });

    /// <summary>
    /// Returns null for broken JSON, missing or out-of-range fields and unknown message types;
    /// the caller ignores those. An unusable member inside "welcome" is skipped on its own, so that
    /// one rider cannot hide the whole group from the others.
    /// </summary>
    public static GroupServerMessage? Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            var dto = JsonSerializer.Deserialize(json, GroupJsonContext.Default.ServerDto);
            return dto?.T switch
            {
                "welcome" => ParseWelcome(dto),
                "join" => TryId(dto.Id, out var id) && CleanNickname(dto.N) is { } name && dto.C is { } color && IsColor(color)
                    ? new GroupJoined(id, name, color)
                    : null,
                "loc" => TryId(dto.Id, out var id) && ParsePosition(dto.La, dto.Lo, dto.S, dto.H) is { } position
                    ? new GroupMoved(id, position)
                    : null,
                "stop" => TryId(dto.Id, out var id) ? new GroupStopped(id) : null,
                "left" => TryId(dto.Id, out var id) ? new GroupLeft(id) : null,
                "off" => TryId(dto.Id, out var id) ? new GroupOffline(id) : null,
                "end" => new GroupEnded(),
                "err" => dto.E is { } code ? new GroupFailed(ParseError(code)) : null,
                _ => null
            };
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            // InvalidOperationException: a string with an unpaired surrogate escape.
            return null;
        }
    }

    private static GroupWelcome? ParseWelcome(ServerDto dto)
    {
        if (dto.Exp is not { } exp || exp <= 0 || exp > DateTimeOffset.MaxValue.ToUnixTimeSeconds() || dto.M is null)
            return null;

        var members = new List<GroupWelcomeMember>(dto.M.Count);
        foreach (var m in dto.M)
        {
            if (m is null || !TryId(m.Id, out var id) || CleanNickname(m.N) is not { } name
                || m.C is not { } color || !IsColor(color))
                continue;

            GroupPosition? position = null;
            var age = TimeSpan.Zero;
            if (m.Loc is { A: { } a } loc && a >= 0 && a <= GroupLimits.Lifetime.TotalSeconds)
            {
                position = ParsePosition(loc.La, loc.Lo, loc.S, loc.H);
                if (position is not null)
                    age = TimeSpan.FromSeconds(a);
            }

            members.Add(new GroupWelcomeMember(id, name, color, position, age));
        }

        return new GroupWelcome(DateTimeOffset.FromUnixTimeSeconds(exp), members);
    }

    // The range patterns are false for NaN and infinity.
    private static GroupPosition? ParsePosition(double? la, double? lo, double? s, double? h)
    {
        if (la is not (>= -90 and <= 90) || lo is not (>= -180 and <= 180))
            return null;
        if (s is { } speed && (!double.IsFinite(speed) || speed < 0))
            return null;
        if (h is { } course && course is not (>= 0 and <= 360))
            return null;

        return new GroupPosition(la.Value, lo.Value, s, h);
    }

    private static GroupError ParseError(string code) => code switch
    {
        "full" => GroupError.Full,
        "notfound" => GroupError.NotFound,
        "expired" => GroupError.Expired,
        "disabled" => GroupError.Disabled,
        "version" => GroupError.Version,
        "bad" => GroupError.Bad,
        "idtaken" => GroupError.IdTaken,
        _ => GroupError.Unknown
    };

    private static bool TryId(string? text, out Guid id) => Guid.TryParse(text, out id) && id != Guid.Empty;

    private static bool IsColor(int color) => color is >= 0 and < GroupLimits.ColorCount;

    // Arabic letter mark, LRM/RLM, line and paragraph separators, embeddings, overrides and isolates.
    // Written as numbers so that no invisible character ever sits in the source.
    private static bool IsDirectionOrLineBreak(char c) =>
        (int)c is 0x061C or 0x200E or 0x200F
            or (>= 0x2028 and <= 0x202E)
            or (>= 0x2066 and <= 0x2069);

    private static string Write(ClientDto dto) => JsonSerializer.Serialize(dto, GroupJsonContext.Default.ClientDto);
}

internal sealed class ClientDto
{
    public int V { get; set; } = GroupProtocol.Version;
    public string T { get; set; } = string.Empty;
    public string? Id { get; set; }
    public string? K { get; set; }
    public string? N { get; set; }
    public int? C { get; set; }
    public double? La { get; set; }
    public double? Lo { get; set; }
    public double? S { get; set; }
    public double? H { get; set; }
}

internal sealed class ServerDto
{
    public string? T { get; set; }
    public long? Exp { get; set; }
    public List<MemberDto?>? M { get; set; }
    public string? Id { get; set; }
    public string? N { get; set; }
    public int? C { get; set; }
    public double? La { get; set; }
    public double? Lo { get; set; }
    public double? S { get; set; }
    public double? H { get; set; }
    public string? E { get; set; }
}

internal sealed class MemberDto
{
    public string? Id { get; set; }
    public string? N { get; set; }
    public int? C { get; set; }
    public PositionDto? Loc { get; set; }
}

internal sealed class PositionDto
{
    public double? La { get; set; }
    public double? Lo { get; set; }
    public double? S { get; set; }
    public double? H { get; set; }
    public double? A { get; set; }
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ClientDto))]
[JsonSerializable(typeof(ServerDto))]
internal sealed partial class GroupJsonContext : JsonSerializerContext;
