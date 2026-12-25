namespace MYG.RideR.Application.Dashboard;

/// <summary>Sesli hız uyarısının sınır seçenekleri ve metinleri.</summary>
public static class SpeedAlertOptions
{
    public const int MinLimitKmh = 30;
    public const int MaxLimitKmh = 200;
    public const int StepKmh = 5;
    public const int DefaultLimitKmh = 90;

    public static IReadOnlyList<int> Limits { get; } =
        Enumerable.Range(0, (MaxLimitKmh - MinLimitKmh) / StepKmh + 1)
            .Select(i => MinLimitKmh + i * StepKmh)
            .ToArray();

    /// <summary>Kayıtlı değeri geçerli bir seçeneğe yuvarlar.</summary>
    public static int Normalize(int limitKmh) =>
        (int)Math.Round(Math.Clamp(limitKmh, MinLimitKmh, MaxLimitKmh) / (double)StepKmh) * StepKmh;

    public static string SpokenText(double speedKmh) => $"Hız sınırı aşıldı. {Math.Round(speedKmh):0}";

    public static string ButtonText(bool enabled, int limitKmh) => enabled ? $"Uyarı {limitKmh}" : "Uyarı kapalı";
}
