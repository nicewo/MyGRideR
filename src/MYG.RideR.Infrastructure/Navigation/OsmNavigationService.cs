using System.Globalization;
using System.Net;
using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.Navigation;

namespace MYG.RideR.Infrastructure.Navigation;

/// <summary>
/// Nominatim search and OSRM routing. Follows the public servers' rules: identifying User-Agent,
/// at least one second between requests, one request at a time and cached search results.
/// </summary>
public sealed class OsmNavigationService : INavigationService
{
    public static readonly TimeSpan MinimumInterval = TimeSpan.FromSeconds(1);
    private const int CacheCapacity = 50;

    private readonly HttpClient _client;
    private readonly string _userAgent;
    private readonly Func<NavigationServers> _servers;
    private readonly TimeProvider _time;
    private readonly Func<TimeSpan, CancellationToken, Task> _delay;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Dictionary<string, IReadOnlyList<PlaceResult>> _cache = new(StringComparer.Ordinal);
    private long? _lastRequest;

    public OsmNavigationService(
        HttpClient client,
        string userAgent,
        Func<NavigationServers> servers,
        TimeProvider? time = null,
        Func<TimeSpan, CancellationToken, Task>? delay = null)
    {
        _client = client;
        _userAgent = userAgent;
        _servers = servers;
        _time = time ?? TimeProvider.System;
        _delay = delay ?? Task.Delay;
    }

    public async Task<IReadOnlyList<PlaceResult>> SearchAsync(string query, CancellationToken cancellationToken = default)
    {
        var text = query.Trim();
        if (text.Length == 0)
            return [];

        var url = $"{_servers().Nominatim}/search?q={Uri.EscapeDataString(text)}&format=jsonv2&limit=10&accept-language=tr";

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_cache.TryGetValue(url, out var cached))
                return cached;

            var (status, body) = await SendAsync(url, cancellationToken).ConfigureAwait(false);
            if (status != HttpStatusCode.OK)
                throw new NavigationException(NavigationError.ServerError);

            var results = OsmResponseParser.ParseSearch(body);
            if (_cache.Count >= CacheCapacity)
                _cache.Clear();
            _cache[url] = results;
            return results;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<NavigationRoute> GetRouteAsync(GeoPoint from, GeoPoint to, CancellationToken cancellationToken = default)
    {
        // OSRM expects longitude first.
        var url = string.Create(
            CultureInfo.InvariantCulture,
            $"{_servers().Osrm}/route/v1/driving/{from.Longitude:F6},{from.Latitude:F6};{to.Longitude:F6},{to.Latitude:F6}?overview=full&geometries=polyline6&steps=true");

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var (status, body) = await SendAsync(url, cancellationToken).ConfigureAwait(false);

            // OSRM reports "no route" as 400 with a JSON code.
            if (status is not (HttpStatusCode.OK or HttpStatusCode.BadRequest))
                throw new NavigationException(NavigationError.ServerError);

            return OsmResponseParser.ParseRoute(body);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<(HttpStatusCode Status, string Body)> SendAsync(string url, CancellationToken cancellationToken)
    {
        if (_lastRequest is { } last)
        {
            var wait = MinimumInterval - _time.GetElapsedTime(last);
            if (wait > TimeSpan.Zero)
                await _delay(wait, cancellationToken).ConfigureAwait(false);
        }

        _lastRequest = _time.GetTimestamp();

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.TryAddWithoutValidation("User-Agent", _userAgent);
            using var response = await _client.SendAsync(request, cancellationToken).ConfigureAwait(false);

            if (response.StatusCode is HttpStatusCode.TooManyRequests
                or HttpStatusCode.BadGateway
                or HttpStatusCode.ServiceUnavailable
                or HttpStatusCode.GatewayTimeout)
            {
                throw new NavigationException(NavigationError.ServerBusy);
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            return (response.StatusCode, body);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new NavigationException(NavigationError.Timeout, ex);
        }
        catch (Exception ex) when (ex is not (NavigationException or OperationCanceledException))
        {
            throw new NavigationException(NavigationError.Unreachable, ex);
        }
    }
}
