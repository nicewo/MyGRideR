namespace MYG.RideR.Application.Navigation;

/// <param name="Maneuver">The next turn or the arrival; null when the server sent no steps.</param>
public sealed record RouteProgress(
    bool OnRoute, double RemainingMeters, RouteManeuver? Maneuver, double ManeuverMeters, int ManeuverIndex);

/// <summary>Follows positions along one route. Not thread safe.</summary>
public sealed class RouteTracker
{
    public const double OffRouteMeters = 50;
    private const double BacktrackMeters = 50;
    private const double PassedMeters = 5;
    private const double AlongPenalty = 0.1;
    private const double VertexToleranceMeters = 10;
    private const double MetersPerDegree = 111_195;

    private readonly IReadOnlyList<GeoPoint> _points;
    private readonly double[] _along;
    private readonly List<(RouteManeuver Maneuver, double Along)> _turns = [];
    private double _progress;

    public RouteTracker(NavigationRoute route)
    {
        _points = route.Points;
        _along = new double[_points.Count];
        for (var i = 1; i < _points.Count; i++)
            _along[i] = _along[i - 1] + Project(_points[i], _points[i - 1], _points[i - 1]).Distance;

        PlaceManeuvers(route.Maneuvers);
    }

    public RouteProgress Update(GeoPoint position)
    {
        // Among the places within reach of the route, the one closest to the last progress wins:
        // this keeps the current pass where the route crosses or retraces itself.
        var best = double.MaxValue;
        var along = _progress;
        for (var i = 1; i < _points.Count; i++)
        {
            if (_along[i] < _progress - BacktrackMeters)
                continue;

            var (distance, fraction) = Project(position, _points[i - 1], _points[i]);
            if (distance > OffRouteMeters)
                continue;

            var candidate = _along[i - 1] + fraction * (_along[i] - _along[i - 1]);
            if (candidate < _progress - BacktrackMeters)
                continue;

            var score = distance + AlongPenalty * Math.Abs(candidate - _progress);
            if (score < best)
            {
                best = score;
                along = candidate;
            }
        }

        var onRoute = best < double.MaxValue;
        if (onRoute)
            _progress = along;

        var remaining = Math.Max(0, _along[^1] - _progress);
        for (var i = 0; i < _turns.Count; i++)
        {
            if (_turns[i].Along > _progress + PassedMeters || i == _turns.Count - 1)
            {
                return new RouteProgress(
                    onRoute, remaining, _turns[i].Maneuver, Math.Max(0, _turns[i].Along - _progress), i);
            }
        }

        return new RouteProgress(onRoute, remaining, null, remaining, -1);
    }

    // The manoeuvre positions are searched forward only, near the distance the server's steps add up to,
    // so a place the route passes twice gets the right pass.
    private void PlaceManeuvers(IReadOnlyList<RouteManeuver> maneuvers)
    {
        var previous = 0.0;
        var step = 0.0;
        foreach (var maneuver in maneuvers)
        {
            var expected = previous + step;
            var bestAlong = previous;
            var bestScore = double.MaxValue;
            for (var i = 1; i < _points.Count; i++)
            {
                if (_along[i] < previous)
                    continue;

                var (distance, fraction) = Project(maneuver.Location, _points[i - 1], _points[i]);
                var along = Math.Max(previous, _along[i - 1] + fraction * (_along[i] - _along[i - 1]));
                var score = distance <= VertexToleranceMeters
                    ? Math.Abs(along - expected)
                    : 1e9 + distance;
                if (score < bestScore)
                {
                    bestScore = score;
                    bestAlong = along;
                }
            }

            previous = bestAlong;
            step = maneuver.StepMeters;
            if (IsAnnounced(maneuver))
                _turns.Add((maneuver, bestAlong));
        }
    }

    // Departure, roundabout exits and "the road goes on" steps are not turns.
    private static bool IsAnnounced(RouteManeuver maneuver) => maneuver.Type switch
    {
        "depart" or "exit roundabout" or "exit rotary" or "use lane" => false,
        "new name" or "continue" or "notification" => maneuver.Modifier is not (null or "straight"),
        _ => true
    };

    // Distance from p to the segment a-b on a local flat projection, and the position on the segment (0..1).
    private static (double Distance, double Fraction) Project(GeoPoint p, GeoPoint a, GeoPoint b)
    {
        var scale = Math.Cos(a.Latitude * Math.PI / 180);
        var bx = (b.Longitude - a.Longitude) * scale * MetersPerDegree;
        var by = (b.Latitude - a.Latitude) * MetersPerDegree;
        var px = (p.Longitude - a.Longitude) * scale * MetersPerDegree;
        var py = (p.Latitude - a.Latitude) * MetersPerDegree;

        var length = bx * bx + by * by;
        var fraction = length > 0 ? Math.Clamp((px * bx + py * by) / length, 0, 1) : 0;
        var dx = px - fraction * bx;
        var dy = py - fraction * by;
        return (Math.Sqrt(dx * dx + dy * dy), fraction);
    }
}
