namespace MYG.RideR.Mobile.Interfaces;

public interface IBatteryOptimization
{
    /// <summary>Platformda pil iyileştirmesi yoksa false; arayüzde hiçbir şey gösterilmez.</summary>
    bool IsSupported { get; }

    bool IsExempt { get; }

    /// <summary>Sistemin pil iyileştirme listesini açar. Açılamazsa false.</summary>
    bool OpenSettings();
}
