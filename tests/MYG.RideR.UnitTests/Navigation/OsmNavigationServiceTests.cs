using System.Net;
using MYG.RideR.Application.Navigation;
using MYG.RideR.Infrastructure.Navigation;

namespace MYG.RideR.UnitTests.Navigation;

public sealed class OsmNavigationServiceTests
{
    private const string SearchJson = """
        [
          {"lat":"39.4242","lon":"29.9833","name":"Vazo Meydanı","display_name":"Vazo Meydanı, Kütahya, Türkiye"},
          {"lat":"39.4000","lon":"29.9000","name":"","display_name":"Atatürk Bulvarı, Kütahya, Türkiye"},
          {"lat":"bozuk","lon":"29.9","display_name":"Atlanır"}
        ]
        """;

    private const string RouteJson = """
        {"code":"Ok","routes":[{"geometry":"_izlhA~rlgdF_{geC~ywl@","distance":12345.6,"duration":754.2,"legs":[{"steps":[]}]}]}
        """;

    [Fact]
    public void Route_steps_become_manoeuvres()
    {
        const string json = """
            {"code":"Ok","routes":[{"geometry":"_izlhA~rlgdF_{geC~ywl@","distance":100,"duration":10,"legs":[{"steps":[
              {"name":"Atatürk Bulvarı","distance":80,"maneuver":{"type":"depart","location":[29.98,39.42]}},
              {"name":"","distance":20,"maneuver":{"type":"roundabout","modifier":"right","exit":2,"location":[29.99,39.43]}},
              {"distance":0,"maneuver":{"type":"arrive"}}]}]}]}
            """;

        var maneuvers = OsmResponseParser.ParseRoute(json).Maneuvers;

        Assert.Equal(2, maneuvers.Count);
        Assert.Equal("Atatürk Bulvarı", maneuvers[0].Street);
        Assert.Equal(new RouteManeuver(new GeoPoint(39.43, 29.99), "roundabout", "right", "", 20, 2), maneuvers[1]);
    }

    private static readonly GeoPoint From = new(39.42, 29.98);
    private static readonly GeoPoint To = new(39.5, 30.01);

    private readonly FakeHandler _handler = new();
    private readonly List<TimeSpan> _delays = [];
    private NavigationServers _servers = NavigationServers.Default;

    private OsmNavigationService Create() => new(
        new HttpClient(_handler),
        "MYG-RideR/9.9",
        () => _servers,
        delay: (wait, _) =>
        {
            _delays.Add(wait);
            return Task.CompletedTask;
        });

    [Fact]
    public async Task Search_parses_results_and_identifies_itself()
    {
        _handler.Body = SearchJson;

        var results = await Create().SearchAsync(" vazo meydanı ");

        Assert.Equal(2, results.Count);
        Assert.Equal("Vazo Meydanı", results[0].Name);
        Assert.Equal(new GeoPoint(39.4242, 29.9833), results[0].Location);
        Assert.Equal("Atatürk Bulvarı", results[1].Name);
        var request = Assert.Single(_handler.Requests);
        Assert.StartsWith("https://nominatim.openstreetmap.org/search?q=vazo%20meydan", request.Url);
        Assert.Contains("accept-language=tr", request.Url);
        Assert.Equal("MYG-RideR/9.9", request.UserAgent);
    }

    [Fact]
    public async Task Same_search_is_answered_from_the_cache()
    {
        _handler.Body = SearchJson;
        var service = Create();

        await service.SearchAsync("vazo");
        await service.SearchAsync("vazo");

        Assert.Single(_handler.Requests);
    }

    [Fact]
    public async Task Requests_are_at_least_a_second_apart()
    {
        _handler.Body = SearchJson;
        var service = Create();

        await service.SearchAsync("bir");
        await service.SearchAsync("iki");

        var wait = Assert.Single(_delays);
        Assert.InRange(wait, TimeSpan.FromMilliseconds(500), OsmNavigationService.MinimumInterval);
    }

    [Fact]
    public async Task Route_sends_longitude_first_and_parses_the_answer()
    {
        _handler.Body = RouteJson;
        _servers = new NavigationServers("https://arama.example", "https://rota.example/osrm");

        var route = await Create().GetRouteAsync(From, To);

        Assert.Equal(
            "https://rota.example/osrm/route/v1/driving/29.980000,39.420000;30.010000,39.500000?overview=full&geometries=polyline6&steps=true",
            Assert.Single(_handler.Requests).Url);
        Assert.Equal(2, route.Points.Count);
        Assert.Equal(12345.6, route.DistanceMeters);
        Assert.Equal(754.2, route.DurationSeconds);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, """{"code":"NoRoute"}""", NavigationError.NoRoute)]
    [InlineData(HttpStatusCode.TooManyRequests, "", NavigationError.ServerBusy)]
    [InlineData(HttpStatusCode.ServiceUnavailable, "", NavigationError.ServerBusy)]
    [InlineData(HttpStatusCode.NotFound, "", NavigationError.ServerError)]
    [InlineData(HttpStatusCode.OK, "<html>", NavigationError.InvalidResponse)]
    public async Task Route_failures_are_reported(HttpStatusCode status, string body, NavigationError expected)
    {
        _handler.Status = status;
        _handler.Body = body;

        var ex = await Assert.ThrowsAsync<NavigationException>(() => Create().GetRouteAsync(From, To));

        Assert.Equal(expected, ex.Error);
    }

    [Theory]
    [InlineData(false, NavigationError.Unreachable)]
    [InlineData(true, NavigationError.Timeout)]
    public async Task Network_failures_are_reported(bool timeout, NavigationError expected)
    {
        _handler.Failure = timeout ? new TaskCanceledException() : new HttpRequestException();

        var ex = await Assert.ThrowsAsync<NavigationException>(() => Create().SearchAsync("vazo"));

        Assert.Equal(expected, ex.Error);
    }

    private sealed class FakeHandler : HttpMessageHandler
    {
        public List<(string Url, string UserAgent)> Requests { get; } = [];
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;
        public string Body { get; set; } = "[]";
        public Exception? Failure { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add((request.RequestUri!.AbsoluteUri, request.Headers.UserAgent.ToString()));
            if (Failure is not null)
                throw Failure;

            return Task.FromResult(new HttpResponseMessage(Status) { Content = new StringContent(Body) });
        }
    }
}
