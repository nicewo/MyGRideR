using MYG.RideR.Core.Domain;

namespace MYG.RideR.Application.Groups;

public enum GroupStatus
{
    Off,
    Connecting,
    Connected,
    Reconnecting,
    Ended
}

public enum GroupProblem
{
    None,
    Unavailable,
    Full,
    NotFound,
    Expired,
    NoInternet,
    UpdateRequired,
    Rejected,
    LocationUnavailable,
    BackgroundUnavailable,
    InvalidCode,
    InvalidNickname,
    NotInGroup
}

/// <param name="Problem">Why the group ended, when <paramref name="Status"/> is Ended.</param>
public sealed record GroupRideSnapshot(
    GroupStatus Status,
    GroupProblem Problem,
    string? Code,
    DateTimeOffset? ExpiresAt,
    bool IsSharing,
    IReadOnlyList<GroupMember> Members);

public static class GroupProblemText
{
    public static string For(GroupProblem problem) => problem switch
    {
        GroupProblem.None => string.Empty,
        GroupProblem.Unavailable =>
            "Grup sürüşü bugünlük kapasiteye ulaştı ya da kapalı. Gösterge ve kayıt çalışmaya devam eder.",
        GroupProblem.Full => "Grup dolu.",
        GroupProblem.NotFound => "Bu kodla bir grup yok.",
        GroupProblem.Expired => "Grubun süresi doldu.",
        GroupProblem.NoInternet => "İnternet bağlantısı yok ya da sunucuya ulaşılamıyor.",
        GroupProblem.UpdateRequired => "Grup sürüşü için uygulamayı güncelleyin.",
        GroupProblem.LocationUnavailable => "Konum alınamadı; paylaşım açılmadı.",
        GroupProblem.BackgroundUnavailable =>
            "Arka plan hizmeti başlatılamadı; paylaşım açılmadı. Uygulama açıkken tekrar deneyin.",
        GroupProblem.InvalidCode =>"Davet kodu geçersiz.",
        GroupProblem.InvalidNickname => "Takma ad 1–20 karakter olmalı.",
        GroupProblem.NotInGroup => "Bir grupta değilsiniz.",
        _ => "Gruba bağlanılamadı."
    };
}
