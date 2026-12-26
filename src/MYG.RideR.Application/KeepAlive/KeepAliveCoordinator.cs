using MYG.RideR.Application.Abstractions;

namespace MYG.RideR.Application.KeepAlive;

/// <summary>
/// Trip recording and group sharing need the same background service. It starts with the first reason
/// and stops when the last one is gone.
/// </summary>
public sealed class KeepAliveCoordinator : IRecordingKeepAlive, IGroupKeepAlive
{
    public const string RecordingText = "Sürüş kaydediliyor";
    public const string SharingText = "Konumun grupla paylaşılıyor";

    // Sharing comes first so that a shortened notification still shows it.
    public const string BothText = SharingText + " · " + RecordingText;

    private readonly IKeepAliveHost _host;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private Reasons _reasons;

    public KeepAliveCoordinator(IKeepAliveHost host) => _host = host;

    [Flags]
    private enum Reasons
    {
        None = 0,
        Recording = 1,
        Group = 2
    }

    Task IRecordingKeepAlive.StartAsync(CancellationToken ct) => AddAsync(Reasons.Recording, ct);

    Task IRecordingKeepAlive.StopAsync(CancellationToken ct) => RemoveAsync(Reasons.Recording, ct);

    Task IGroupKeepAlive.StartAsync(CancellationToken ct) => AddAsync(Reasons.Group, ct);

    Task IGroupKeepAlive.StopAsync(CancellationToken ct) => RemoveAsync(Reasons.Group, ct);

    private async Task AddAsync(Reasons reason, CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            if (_reasons.HasFlag(reason))
                return;

            var next = _reasons | reason;
            if (_reasons == Reasons.None)
                await _host.StartAsync(TextFor(next), ct);
            else
                await TryUpdateAsync(next, ct);

            _reasons = next;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task RemoveAsync(Reasons reason, CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            if (!_reasons.HasFlag(reason))
                return;

            _reasons &= ~reason;
            if (_reasons == Reasons.None)
                await _host.StopAsync(ct);
            else
                await TryUpdateAsync(_reasons, ct);
        }
        finally
        {
            _gate.Release();
        }
    }

    // A stale notification text must not cost the other reason its running service.
    private async Task TryUpdateAsync(Reasons reasons, CancellationToken ct)
    {
        try
        {
            await _host.UpdateAsync(TextFor(reasons), ct);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }

    private static string TextFor(Reasons reasons) => reasons switch
    {
        Reasons.Recording => RecordingText,
        Reasons.Group => SharingText,
        _ => BothText
    };
}
