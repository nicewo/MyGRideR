using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.Navigation;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.UnitTests.Navigation;

public sealed class RouteGuideTests
{
    // Metres east/north of an origin, so that the routes below read as a drawing.
    private const double Degree = 111_195;
    private static readonly double Scale = Math.Cos(39.0 * Math.PI / 180);

    private readonly FakeService _service = new();
    private readonly NavigationSession _session = new();

    private static GeoPoint At(double east, double north) =>
        new(39.0 + north / Degree, 29.0 + east / (Degree * Scale));

    private static LocationSample Sample(double east, double north, int second, double accuracy = 5)
    {
        var point = At(east, north);
        return new LocationSample(
            point.Latitude, point.Longitude, DateTimeOffset.UnixEpoch.AddSeconds(second), accuracyMeters: accuracy);
    }

    private static RouteManeuver Turn(double east, double north, string type, string? modifier, double step) =>
        new(At(east, north), type, modifier, "Cadde", step);

    // 500 m north, then right and 500 m east.
    private static NavigationRoute Corner() => new([At(0, 0), At(0, 500), At(500, 500)], 1000, 120)
    {
        Maneuvers =
        [
            Turn(0, 0, "depart", null, 500),
            Turn(0, 500, "turn", "right", 500),
            Turn(500, 500, "arrive", null, 0)
        ]
    };

    private RouteGuide Start(NavigationRoute route)
    {
        _session.Route = new ActiveRoute("Hedef", route, false) { Target = route.Points[^1] };
        return new RouteGuide(_session, _service);
    }

    [Fact]
    public void Approaching_a_turn_warns_at_300_and_50_metres_once()
    {
        var guide = Start(Corner());

        Assert.Null(guide.Update(Sample(0, 0, 0)));
        Assert.Equal("500 m sonra sağa", guide.Card!.Instruction);
        Assert.Equal("Cadde", guide.Card.Street);
        Assert.Equal("1,0 km kaldı", guide.Card.Remaining);

        Assert.Equal("300 metre sonra sağa.", guide.Update(Sample(0, 201, 1)));
        Assert.Null(guide.Update(Sample(0, 250, 2)));
        Assert.Equal("50 metre sonra sağa.", guide.Update(Sample(0, 452, 3)));
        Assert.Null(guide.Update(Sample(0, 480, 4)));
        Assert.Equal("→", guide.Card.Arrow);
    }

    [Fact]
    public void Passed_turn_gives_way_to_the_next_one()
    {
        var guide = Start(Corner());
        guide.Update(Sample(0, 480, 0));

        guide.Update(Sample(60, 500, 1));

        Assert.Equal("440 m sonra hedef", guide.Card!.Instruction);
    }

    [Fact]
    public void Route_crossing_itself_keeps_the_current_pass()
    {
        // North through (0,200), a loop, then back west through the same point.
        var tracker = new RouteTracker(new NavigationRoute(
            [At(0, 0), At(0, 400), At(200, 400), At(200, 200), At(-200, 200)], 1400, 200));

        Assert.Equal(1000, tracker.Update(At(0, 200)).RemainingMeters, 0);
        tracker.Update(At(0, 400));
        tracker.Update(At(200, 400));
        tracker.Update(At(200, 200));

        Assert.Equal(200, tracker.Update(At(0, 200)).RemainingMeters, 0);
    }

    [Fact]
    public void Out_and_back_route_does_not_jump_to_the_return_leg()
    {
        var tracker = new RouteTracker(new NavigationRoute([At(0, 0), At(0, 500), At(0, 0)], 1000, 100));

        Assert.Equal(900, tracker.Update(At(0, 100)).RemainingMeters, 0);
        Assert.Equal(600, tracker.Update(At(0, 400)).RemainingMeters, 0);
    }

    [Fact]
    public void Arrival_30_metres_before_the_end_removes_the_route()
    {
        var guide = Start(Corner());
        guide.Update(Sample(0, 500, 0));
        guide.Update(Sample(400, 500, 1));

        var speech = guide.Update(Sample(475, 500, 2));

        Assert.Equal(TurnText.ArrivedSpeech, speech);
        Assert.Null(_session.Route);
        Assert.Null(guide.Card);
    }

    [Fact]
    public async Task Leaving_the_route_for_10_seconds_reroutes_at_most_every_30_seconds()
    {
        var guide = Start(Corner());
        _service.Failure = new NavigationException(NavigationError.Unreachable);
        var old = _session.Route;

        guide.Update(Sample(100, 100, 0));
        guide.Update(Sample(100, 100, 9));
        Assert.Equal(0, _service.Calls);

        guide.Update(Sample(100, 100, 10));
        await guide.Rerouting;
        Assert.Equal(1, _service.Calls);
        Assert.Same(old, _session.Route);
        Assert.Equal("Rotanın dışındasınız", guide.Card!.Instruction);

        for (var second = 11; second < 40; second += 5)
            guide.Update(Sample(100, 100, second));
        Assert.Equal(1, _service.Calls);

        _service.Failure = null;
        guide.Update(Sample(100, 100, 41));
        await guide.Rerouting;
        Assert.Equal(2, _service.Calls);
        Assert.NotSame(old, _session.Route);
        Assert.True(_session.Route!.IsReroute);
        Assert.Equal(old!.Target, _session.Route.Target);
    }

    [Fact]
    public void Poor_accuracy_and_short_deviations_are_ignored()
    {
        var guide = Start(Corner());

        guide.Update(Sample(0, 100, 0));
        guide.Update(Sample(300, 100, 20, accuracy: 80));
        guide.Update(Sample(40, 100, 30));
        guide.Update(Sample(100, 100, 31));
        guide.Update(Sample(0, 100, 36));
        guide.Update(Sample(100, 100, 42));

        Assert.Equal(0, _service.Calls);
    }

    private sealed class FakeService : INavigationService
    {
        public int Calls { get; private set; }
        public NavigationException? Failure { get; set; }

        public Task<IReadOnlyList<PlaceResult>> SearchAsync(string query, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<PlaceResult>>([]);

        public Task<NavigationRoute> GetRouteAsync(GeoPoint from, GeoPoint to, CancellationToken cancellationToken = default)
        {
            Calls++;
            return Failure is null ? Task.FromResult(new NavigationRoute([from, to], 1000, 60)) : throw Failure;
        }
    }
}
