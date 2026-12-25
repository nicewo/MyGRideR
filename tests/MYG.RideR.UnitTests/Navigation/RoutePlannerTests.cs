using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.Navigation;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.UnitTests.Navigation;

public sealed class RoutePlannerTests
{
    private static readonly PlaceResult Place = new("Vazo", "Vazo Meydanı, Kütahya", new GeoPoint(39.42, 29.98));

    private readonly FakeService _service = new();
    private readonly NavigationSession _session = new();

    private RoutePlanner Create() => new(_service, _session);

    [Fact]
    public async Task Empty_query_sends_nothing()
    {
        var outcome = await Create().SearchAsync("   ");

        Assert.Equal(RoutePlanner.EmptyQueryMessage, outcome.Message);
        Assert.Equal(0, _service.Calls);
    }

    [Fact]
    public async Task No_result_and_server_errors_give_a_message()
    {
        Assert.Equal(RoutePlanner.NoResultMessage, (await Create().SearchAsync("x")).Message);

        _service.Failure = new NavigationException(NavigationError.ServerBusy);
        Assert.Equal(_service.Failure.Message, (await Create().SearchAsync("x")).Message);
    }

    [Fact]
    public async Task Without_origin_no_route_is_requested()
    {
        var outcome = await Create().RouteToAsync(Place);

        Assert.Equal(RoutePlanner.NoOriginMessage, outcome.Error);
        Assert.Equal(0, _service.Calls);
    }

    [Fact]
    public async Task Route_is_stored_and_a_failure_keeps_the_previous_one()
    {
        _session.Origin = new RouteOrigin(new GeoPoint(39.4, 29.9), true);

        Assert.True((await Create().RouteToAsync(Place)).Success);
        var stored = _session.Route!;
        Assert.Equal("Vazo", stored.Destination);
        Assert.True(stored.FromApproximateOrigin);

        _service.Failure = new NavigationException(NavigationError.NoRoute);
        Assert.False((await Create().RouteToAsync(Place)).Success);
        Assert.Same(stored, _session.Route);
    }

    [Fact]
    public void Origin_prefers_gps_then_approximate()
    {
        var gps = new LocationSample(39.1, 29.1, DateTimeOffset.UnixEpoch);
        var approximate = new ApproximateLocation(39.2, 29.2, 500, TimeSpan.Zero);

        Assert.Equal(new RouteOrigin(new GeoPoint(39.1, 29.1), false), RouteOrigin.Select(gps, approximate));
        Assert.Equal(new RouteOrigin(new GeoPoint(39.2, 29.2), true), RouteOrigin.Select(null, approximate));
        Assert.Null(RouteOrigin.Select(null, null));
    }

    [Theory]
    [InlineData(850, "850 m")]
    [InlineData(12345, "12,3 km")]
    [InlineData(250400, "250 km")]
    public void Formats_distance(double meters, string expected) =>
        Assert.Equal(expected, RouteText.Distance(meters));

    [Theory]
    [InlineData(10, "1 dk")]
    [InlineData(754, "13 dk")]
    [InlineData(3900, "1 sa 5 dk")]
    public void Formats_duration(double seconds, string expected) =>
        Assert.Equal(expected, RouteText.Duration(seconds));

    [Theory]
    [InlineData("", true, "https://varsayilan")]
    [InlineData(" https://sunucu.example/osrm/ ", true, "https://sunucu.example/osrm")]
    [InlineData("http://sunucu.example", false, "https://varsayilan")]
    [InlineData("sunucu.example", false, "https://varsayilan")]
    [InlineData("https://a:b@sunucu.example", false, "https://varsayilan")]
    [InlineData("https://sunucu.example/?k=1", false, "https://varsayilan")]
    public void Server_address_must_be_https(string input, bool valid, string expected)
    {
        Assert.Equal(valid, NavigationServers.TryNormalize(input, "https://varsayilan", out var url));
        Assert.Equal(expected, url);
    }

    private sealed class FakeService : INavigationService
    {
        public int Calls { get; private set; }
        public NavigationException? Failure { get; set; }

        public Task<IReadOnlyList<PlaceResult>> SearchAsync(string query, CancellationToken cancellationToken = default)
        {
            Calls++;
            return Failure is null ? Task.FromResult<IReadOnlyList<PlaceResult>>([]) : throw Failure;
        }

        public Task<NavigationRoute> GetRouteAsync(GeoPoint from, GeoPoint to, CancellationToken cancellationToken = default)
        {
            Calls++;
            return Failure is null ? Task.FromResult(new NavigationRoute([from, to], 1000, 60)) : throw Failure;
        }
    }
}
