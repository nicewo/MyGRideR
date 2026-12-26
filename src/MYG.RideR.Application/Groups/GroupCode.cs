using MYG.RideR.Core.Domain;

namespace MYG.RideR.Application.Groups;

/// <summary>Invite code: 8 characters from an alphabet without 0 O 1 I L, shown as K7M4-P2QX.</summary>
public static class GroupCode
{
    public const string Alphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

    /// <summary>Upper-cases (culture independent) and drops spaces and hyphens. Does not validate.</summary>
    public static string Normalize(string? input) =>
        string.Concat((input ?? string.Empty).Where(c => c != '-' && !char.IsWhiteSpace(c)))
            .ToUpperInvariant();

    public static bool IsValid(string? code) =>
        code is { Length: GroupLimits.CodeLength } && code.All(Alphabet.Contains);

    public static bool TryNormalize(string? input, out string code)
    {
        code = Normalize(input);
        if (IsValid(code))
            return true;

        code = string.Empty;
        return false;
    }

    /// <summary>Display form; anything that is not a valid code is returned unchanged.</summary>
    public static string Format(string code) =>
        TryNormalize(code, out var normalized)
            ? $"{normalized[..4]}-{normalized[4..]}"
            : code;
}
