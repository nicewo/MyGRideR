namespace MYG.RideR.Application.Dashboard;

/// <summary>Sayısal değerler Preferences'ta saklanır; sıraları değiştirilmez.</summary>
public enum KeepScreenOnMode
{
    Off,
    WhileRecording,
    WithDashboard,
}

public static class KeepScreenOnPolicy
{
    public const KeepScreenOnMode Default = KeepScreenOnMode.WhileRecording;

    public static KeepScreenOnMode Normalize(int value) =>
        Enum.IsDefined((KeepScreenOnMode)value) ? (KeepScreenOnMode)value : Default;

    /// <param name="dashboardInFront">Gösterge sayfası görünür ve uygulama ön planda.</param>
    public static bool ShouldKeepOn(KeepScreenOnMode mode, bool isRecording, bool dashboardInFront) =>
        dashboardInFront && mode switch
        {
            KeepScreenOnMode.WhileRecording => isRecording,
            KeepScreenOnMode.WithDashboard => true,
            _ => false,
        };
}
