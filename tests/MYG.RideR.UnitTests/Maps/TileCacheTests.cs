using System.Net;
using System.Net.Http.Headers;
using MYG.RideR.Application.Dashboard;
using MYG.RideR.Infrastructure.Maps;

namespace MYG.RideR.UnitTests.Maps;

public sealed class TileCacheTests : IDisposable
{
    private const string Url = "https://tile.example.org/1/2/3.png";

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "myg-tiles-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTime _time = new();

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public void Write_ThenRead_ReturnsDataAndExpiry()
    {
        var cache = CreateCache();
        var expires = _time.Now.AddDays(7);

        cache.Write("a", [1, 2, 3], expires);
        var tile = cache.TryRead("a");

        Assert.NotNull(tile);
        Assert.Equal(new byte[] { 1, 2, 3 }, tile.Data);
        Assert.Equal(expires, tile.ExpiresAt);
    }

    [Fact]
    public void OverLimit_DeletesLeastRecentlyUsed()
    {
        var cache = CreateCache(maxBytes: 400); // each file is 116 bytes
        foreach (var key in new[] { "a", "b", "c" })
        {
            cache.Write(key, new byte[100], _time.Now);
            _time.Now = _time.Now.AddMinutes(1);
        }

        cache.TryRead("a"); // "b" is now the oldest
        _time.Now = _time.Now.AddMinutes(1);
        cache.Write("d", new byte[100], _time.Now);

        Assert.Null(cache.TryRead("b"));
        Assert.NotNull(cache.TryRead("a"));
        Assert.NotNull(cache.TryRead("d"));
        Assert.True(cache.GetSizeBytes() <= 400);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(50)]
    public void TruncatedFile_IsIgnoredAndRemoved(int keep)
    {
        var cache = CreateCache();
        cache.Write("a", new byte[100], _time.Now);
        var path = Directory.GetFiles(_directory).Single();
        File.WriteAllBytes(path, File.ReadAllBytes(path)[..keep]);

        Assert.Null(cache.TryRead("a"));
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void Clear_RemovesOnlyCacheFiles()
    {
        var cache = CreateCache();
        cache.Write("a", new byte[100], _time.Now);
        var other = Path.Combine(_directory, "myg-rider.db");
        File.WriteAllText(other, "trips");

        cache.Clear();

        Assert.Equal(0, cache.GetSizeBytes());
        Assert.True(File.Exists(other));
    }

    [Fact]
    public async Task Handler_SendsAppUserAgent_AndServesFromCacheForSevenDays()
    {
        var server = new FakeServer();
        using var client = CreateClient(server);
        using var request = new HttpRequestMessage(HttpMethod.Get, Url);
        request.Headers.TryAddWithoutValidation("User-Agent", "library-default");

        await client.SendAsync(request);
        _time.Now = _time.Now.AddDays(6);
        var second = await client.GetByteArrayAsync(Url);

        Assert.Equal(1, server.Calls);
        Assert.Equal("MYG-RideR/1.0.0", server.UserAgent);
        Assert.Equal(server.Body, second);
    }

    [Fact]
    public async Task Handler_HonorsLongerServerLifetime()
    {
        var server = new FakeServer { MaxAge = TimeSpan.FromDays(30) };
        using var client = CreateClient(server);

        await client.GetByteArrayAsync(Url);
        _time.Now = _time.Now.AddDays(20);
        await client.GetByteArrayAsync(Url);

        Assert.Equal(1, server.Calls);
    }

    [Fact]
    public async Task Handler_Offline_ServesExpiredTile()
    {
        var server = new FakeServer();
        using var client = CreateClient(server);
        await client.GetByteArrayAsync(Url);
        _time.Now = _time.Now.AddDays(8);
        server.Offline = true;

        var data = await client.GetByteArrayAsync(Url);

        Assert.Equal(2, server.Calls);
        Assert.Equal(server.Body, data);
    }

    [Fact]
    public async Task Handler_Offline_WithoutCachedTile_Fails()
    {
        using var client = CreateClient(new FakeServer { Offline = true });

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetByteArrayAsync(Url));
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, "image/png")]
    [InlineData(HttpStatusCode.OK, "text/html")]
    public async Task Handler_DoesNotStoreErrorsOrNonImages(HttpStatusCode status, string mediaType)
    {
        using var client = CreateClient(new FakeServer { Status = status, MediaType = mediaType });

        await client.GetAsync(Url);

        Assert.Equal(0, CreateCache().GetSizeBytes());
    }

    [Fact]
    public void SizeText_IsInMegabytes() =>
        Assert.Equal("Harita önbelleği: 1,5 MB", MapCacheText.From(1024 * 1536));

    private DiskTileCache CreateCache(long maxBytes = DiskTileCache.DefaultMaxBytes) => new(_directory, maxBytes, _time);

    private HttpClient CreateClient(FakeServer server) =>
        new(new TileCacheHandler(CreateCache(), "MYG-RideR/1.0.0", server, _time));

    private sealed class FakeTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class FakeServer : HttpMessageHandler
    {
        public byte[] Body { get; } = [9, 8, 7];
        public int Calls { get; private set; }
        public string? UserAgent { get; private set; }
        public bool Offline { get; set; }
        public TimeSpan? MaxAge { get; init; }
        public HttpStatusCode Status { get; init; } = HttpStatusCode.OK;
        public string MediaType { get; init; } = "image/png";

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            UserAgent = request.Headers.UserAgent.ToString();
            if (Offline)
                throw new HttpRequestException("offline");

            var content = new ByteArrayContent(Body);
            content.Headers.ContentType = new MediaTypeHeaderValue(MediaType);
            var response = new HttpResponseMessage(Status) { Content = content };
            if (MaxAge is { } maxAge)
                response.Headers.CacheControl = new CacheControlHeaderValue { MaxAge = maxAge };
            return Task.FromResult(response);
        }
    }
}
