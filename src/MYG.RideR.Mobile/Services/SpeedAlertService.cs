using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.Dashboard;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.Mobile.Services;

/// <summary>
/// Canlı konum akışını dinleyip sesli hız uyarısı verir. Sayfalardan bağımsızdır (ekran kapalı kayıtta da çalışır);
/// konum akışını kendisi açmaz.
/// </summary>
public sealed class SpeedAlertService
{
    private readonly ILiveLocationFeed _liveFeed;
    private readonly SpeechService _speech;
    private readonly SpeedAlertMonitor _monitor = new();
    private readonly object _lock = new();
    private bool _started;

    public SpeedAlertService(ILiveLocationFeed liveFeed, SpeechService speech)
    {
        _liveFeed = liveFeed;
        _speech = speech;
    }

    public void Start()
    {
        lock (_lock)
        {
            if (_started)
                return;
            _started = true;
            _liveFeed.SampleReceived += OnSampleReceived;
        }
    }

    private void OnSampleReceived(LocationSample sample)
    {
        // Olay konum kaydıyla paylaşılır: buradaki hiçbir hata diğer dinleyicileri etkilememeli.
        try
        {
            bool alert;
            lock (_lock)
            {
                if (!SpeedAlertSettings.Enabled)
                {
                    _monitor.Reset();
                    return;
                }

                alert = _monitor.ShouldAlert(sample, SpeedAlertSettings.LimitKmh);
            }

            if (alert)
                _ = _speech.SpeakAsync(SpeedAlertOptions.SpokenText(sample.SpeedMetersPerSecond!.Value * 3.6));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }
}
