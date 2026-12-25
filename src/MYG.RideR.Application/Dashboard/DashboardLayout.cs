namespace MYG.RideR.Application.Dashboard;

/// <summary>Gösterge paneli yerleşim hesapları (cihazdan bağımsız birim).</summary>
public static class DashboardLayout
{
    public const double PortraitGaugeDiameter = 340;
    public const double PortraitMapHeight = 260;

    private const double GaugeMargin = 4;
    private const double MaxGaugeWidthShare = 0.55;
    private const double MinLandscapeMapHeight = 160;

    /// <summary>Genişlik yükseklikten büyükse iki sütunlu düzen kullanılır.</summary>
    public static bool IsLandscape(double width, double height) =>
        width > 0 && height > 0 && width > height;

    /// <summary>Yatayda kadran çapı: yüksekliğe tamamen sığar, sağ sütuna da yer bırakır.</summary>
    public static double LandscapeGaugeDiameter(double bodyWidth, double bodyHeight) =>
        Math.Max(0, Math.Floor(Math.Min(bodyHeight - 2 * GaugeMargin, bodyWidth * MaxGaugeWidthShare)));

    public static double LandscapeMapHeight(double bodyHeight, double maxHeight = PortraitMapHeight) =>
        Math.Clamp(bodyHeight, MinLandscapeMapHeight, maxHeight);
}
