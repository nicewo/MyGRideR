namespace MYG.RideR.Mobile.Interfaces;

public interface IAppUpdater
{
    /// <summary>Raised (on any thread) when <see cref="StatusText"/> changes.</summary>
    event EventHandler? StatusChanged;

    /// <summary>Short Turkish status for the Settings page.</summary>
    string StatusText { get; }

    /// <summary>True when an update is downloaded or waiting for a permission; the app should check again on resume.</summary>
    bool NeedsAttention { get; }

    /// <summary>
    /// Checks GitHub for a newer build and downloads it. If the update can be installed silently it is
    /// deferred until the app goes to background; otherwise the installer is started. Never throws.
    /// </summary>
    Task CheckAsync(bool userInitiated = false, CancellationToken cancellationToken = default);

    /// <summary>App left the foreground: install a downloaded update silently if possible (no ride recording).</summary>
    void OnAppBackgrounded();
}
