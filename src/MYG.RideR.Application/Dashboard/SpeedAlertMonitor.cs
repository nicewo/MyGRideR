using MYG.RideR.Core.Domain;

namespace MYG.RideR.Application.Dashboard;

/// <summary>Konum örneklerinden hız sınırı uyarısının ne zaman verileceğine karar verir. İş parçacığı güvenli değildir.</summary>
public sealed class SpeedAlertMonitor
{
    public const int RequiredConsecutiveSamples = 2;
    public const double HysteresisKmh = 5;
    public static readonly TimeSpan RepeatInterval = TimeSpan.FromSeconds(30);

    private int _above;
    private DateTimeOffset? _lastAlert;

    public bool ShouldAlert(LocationSample sample, int limitKmh)
    {
        if (sample.SpeedMetersPerSecond is not { } speed
            || sample.AccuracyMeters is { } accuracy && accuracy > TrackingThresholds.MaxAccuracyMeters)
            return false;

        var kmh = speed * 3.6;
        if (kmh <= limitKmh)
        {
            _above = 0;
            if (kmh < limitKmh - HysteresisKmh)
                _lastAlert = null;
            return false;
        }

        if (_above < RequiredConsecutiveSamples)
            _above++;
        if (_above < RequiredConsecutiveSamples)
            return false;

        if (_lastAlert is { } last && sample.Timestamp - last < RepeatInterval)
            return false;

        _lastAlert = sample.Timestamp;
        return true;
    }

    public void Reset()
    {
        _above = 0;
        _lastAlert = null;
    }
}
