namespace MYG.RideR.Mobile.Services;

/// <summary>MAUI TextToSpeech sarmalayıcısı: Türkçe ses, üst üste konuşma yok, hata dışarı sızmaz.</summary>
public sealed class SpeechService
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);
    private int _speaking;

    /// <returns>Ses motoru çalışmadıysa false. Zaten konuşuluyorsa metin atlanır ve true döner.</returns>
    public async Task<bool> SpeakAsync(string text)
    {
        if (Interlocked.Exchange(ref _speaking, 1) == 1)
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
            Interlocked.Exchange(ref _speaking, 0);
        }
    }
}
