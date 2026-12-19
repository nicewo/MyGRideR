using MYG.RideR.Mobile.Interfaces;

namespace MYG.RideR.Mobile.Services;

public sealed class NoOpAppUpdater : IAppUpdater
{
    public event EventHandler? StatusChanged
    {
        add { }
        remove { }
    }

    public string StatusText => "Otomatik güncelleme bu derlemede kapalı";

    public bool NeedsAttention => false;

    public Task CheckAsync(bool userInitiated = false, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public void OnAppBackgrounded()
    {
    }
}
