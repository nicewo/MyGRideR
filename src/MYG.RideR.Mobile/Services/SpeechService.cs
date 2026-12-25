namespace MYG.RideR.Mobile.Services;

/// <summary>MAUI TextToSpeech sarmalayıcısı: Türkçe ses, üst üste konuşma yok, hata dışarı sızmaz.</summary>
public sealed class SpeechService
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);
    // Bundan uzun bekleyen uyarı bayatlar ve atlanır.
    private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(6);
    private readonly SemaphoreSlim _speaking = new(1, 1);

    /// <returns>
    /// Ses motoru çalışmadıysa false. Konuşma sürüyorsa bitmesi beklenir (hız ve dönüş uyarısı üst üste binmez);
    /// uzun sürerse metin atlanır ve true döner.
    /// </returns>
    public async Task<bool> SpeakAsync(string text)
    {
        if (!await _speaking.WaitAsync(MaxWait))
            return true;

        try
        {
            using var cts = new CancellationTokenSource(Timeout);
            var locales = await TextToSpeech.Default.GetLocalesAsync().WaitAsync(cts.Token);
            var turkish = locales.FirstOrDefault(l => l.Language.StartsWith("tr", StringComparison.OrdinalIgnoreCase));
            await TextToSpeech.Default
                .SpeakAsync(text, new SpeechOptions { Locale = turkish }, cts.Token)
                .WaitAsync(cts.Token);
            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            return false;
        }
        finally
        {
            _speaking.Release();
        }
    }
}
