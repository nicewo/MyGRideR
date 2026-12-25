using System.Net;
using System.Net.Http.Headers;

namespace MYG.RideR.Infrastructure.Maps;

/// <summary>
/// Serves tiles from <see cref="DiskTileCache"/> while fresh, downloads them otherwise, and falls back
/// to an expired copy when the download fails. Only requests made by the map pass through; nothing is prefetched.
/// </summary>
public sealed class TileCacheHandler : DelegatingHandler
{
    public static readonly TimeSpan MinimumLifetime = TimeSpan.FromDays(7);

    private readonly DiskTileCache _cache;
    private readonly string _userAgent;
    private readonly TimeProvider _time;
    private readonly TimeSpan _timeout;

    public TileCacheHandler(
        DiskTileCache cache,
        string userAgent,
        HttpMessageHandler innerHandler,
        TimeProvider? time = null,
        TimeSpan? timeout = null)
        : base(innerHandler)
    {
        _cache = cache;
        _userAgent = userAgent;
        _time = time ?? TimeProvider.System;
        _timeout = timeout ?? TimeSpan.FromSeconds(15);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // Replaces whatever the map library put there.
        request.Headers.Remove("User-Agent");
        request.Headers.TryAddWithoutValidation("User-Agent", _userAgent);

        if (request.Method != HttpMethod.Get || request.RequestUri is null)
            return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);

        var key = request.RequestUri.AbsoluteUri;
        var cached = _cache.TryRead(key);
        if (cached is not null && cached.ExpiresAt > _time.GetUtcNow())
            return FromCache(request, cached);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_timeout);

        HttpResponseMessage? response = null;
        try
        {
            response = await base.SendAsync(request, timeout.Token).ConfigureAwait(false);

            // A captive portal answers 200 with HTML; only images are stored.
            if (response.StatusCode == HttpStatusCode.OK
                && response.Content.Headers.ContentType?.MediaType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) == true)
            {
                await response.Content.LoadIntoBufferAsync(timeout.Token).ConfigureAwait(false);
                var data = await response.Content.ReadAsByteArrayAsync(timeout.Token).ConfigureAwait(false);
                _cache.Write(key, data, ExpiryOf(response));
                return response;
            }
        }
        catch (Exception) when (cached is not null)
        {
            response?.Dispose();
            return FromCache(request, cached);
        }

        if (cached is null)
            return response;

        response.Dispose();
        return FromCache(request, cached);
    }

    private DateTimeOffset ExpiryOf(HttpResponseMessage response)
    {
        var now = _time.GetUtcNow();
        var minimum = now + MinimumLifetime;
        var server = response.Headers.CacheControl?.MaxAge is { } maxAge
            ? now + maxAge
            : response.Content.Headers.Expires;

        return server > minimum ? server.Value : minimum;
    }

    private static HttpResponseMessage FromCache(HttpRequestMessage request, CachedTile tile)
    {
        var content = new ByteArrayContent(tile.Data);
        content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = content, RequestMessage = request };
    }
}
