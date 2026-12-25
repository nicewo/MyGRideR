using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.Navigation;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.Mobile.Services;

/// <summary>
/// Canlı GPS akışını rota takibine verir ve sesli dönüş uyarısını söyler. Sayfalardan bağımsızdır
/// (ekran kapalı kayıtta da çalışır); konum akışını kendisi açmaz.
/// </summary>
public sealed class RouteGuidanceService
{
    private readonly ILiveLocationFeed _liveFeed;
    private readonly RouteGuide _guide;
    private readonly SpeechService _speech;
    private bool _started;

    public RouteGuidanceService(ILiveLocationFeed liveFeed, RouteGuide guide, SpeechService speech)
    {
        _liveFeed = liveFeed;
        _guide = guide;
        _speech = speech;
    }

    public void Start()
    {
        if (_started)
            return;
        _started = true;
        _liveFeed.SampleReceived += OnSampleReceived;
    }

    private void OnSampleReceived(LocationSample sample)
    {
        // Olay konum kaydıyla paylaşılır: buradaki hiçbir hata diğer dinleyicileri etkilememeli.
        try
        {
            var text = _guide.Update(sample);
            if (text is not null && RouteVoiceSettings.Enabled)
                _ = _speech.SpeakAsync(text);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }
}
