namespace MYG.RideR.Application.Dashboard;

public static class BatteryRestriction
{
    /// <summary>Toast iki satırla sınırlı olduğundan kısa tutulur.</summary>
    public const string RecordingNotice = "Pil kısıtlaması kaydı durdurabilir. Ayarlar'dan kontrol edin.";

    public static string StatusText(bool isExempt) =>
        isExempt ? "Arka planda kayıt serbest" : "Arka planda kayıt kısıtlı olabilir";

    /// <summary>Kayıt başlarken bilgi en çok bir kez, yalnızca muaf değilken verilir.</summary>
    public static bool ShouldNotify(bool isExempt, bool alreadyNotified) => !isExempt && !alreadyNotified;
}
