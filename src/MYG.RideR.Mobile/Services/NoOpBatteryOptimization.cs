using MYG.RideR.Mobile.Interfaces;

namespace MYG.RideR.Mobile.Services;

public sealed class NoOpBatteryOptimization : IBatteryOptimization
{
    public bool IsSupported => false;

    public bool IsExempt => true;

    public bool OpenSettings() => false;
}
