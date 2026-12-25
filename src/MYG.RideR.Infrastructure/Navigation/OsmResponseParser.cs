using System.Globalization;
using System.Text.Json;
using MYG.RideR.Application.Navigation;

namespace MYG.RideR.Infrastructure.Navigation;

/// <summary>Parses Nominatim (<c>format=jsonv2</c>) and OSRM route responses.</summary>
public static class OsmResponseParser
{
    public static IReadOnlyList<PlaceResult> ParseSearch(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
                throw new NavigationException(NavigationError.InvalidResponse);

            var results = new List<PlaceResult>();
            foreach (var item in document.RootElement.EnumerateArray())
            {
                var address = Text(item, "display_name");
                if (address is null
                    || !TryCoordinate(Text(item, "lat"), 90, out var lat)
                    || !TryCoordinate(Text(item, "lon"), 180, out var lon))
                {
                    continue;
                }

                var name = Text(item, "name") ?? address.Split(',')[0].Trim();
                results.Add(new PlaceResult(name, address, new GeoPoint(lat, lon)));
            }

            return results;
        }
        catch (JsonException ex)
        {
            throw new NavigationException(NavigationError.InvalidResponse, ex);
        }
    }

    public static NavigationRoute ParseRoute(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var code = Text(root, "code");
            if (code is "NoRoute" or "NoSegment")
                throw new NavigationException(NavigationError.NoRoute);
            if (code != "Ok")
                throw new NavigationException(NavigationError.ServerError);

            var routes = root.GetProperty("routes");
            if (routes.GetArrayLength() == 0)
                throw new NavigationException(NavigationError.NoRoute);

            var route = routes[0];
            var points = Polyline6.Decode(route.GetProperty("geometry").GetString() ?? string.Empty);
            if (points.Count < 2)
                throw new NavigationException(NavigationError.NoRoute);

            return new NavigationRoute(
                points,
                route.GetProperty("distance").GetDouble(),
                route.GetProperty("duration").GetDouble())
            {
                Maneuvers = ParseManeuvers(route)
            };
        }
        catch (Exception ex) when (ex is JsonException or FormatException or KeyNotFoundException or InvalidOperationException)
        {
            throw new NavigationException(NavigationError.InvalidResponse, ex);
        }
    }

    // A step without a usable position is skipped: the route itself is still good.
    private static IReadOnlyList<RouteManeuver> ParseManeuvers(JsonElement route)
    {
        var maneuvers = new List<RouteManeuver>();
        if (!route.TryGetProperty("legs", out var legs))
            return maneuvers;

        foreach (var leg in legs.EnumerateArray())
        {
            if (!leg.TryGetProperty("steps", out var steps))
                continue;

            foreach (var step in steps.EnumerateArray())
            {
                if (!step.TryGetProperty("maneuver", out var maneuver)
                    || Text(maneuver, "type") is not { } type
                    || !maneuver.TryGetProperty("location", out var location)
                    || location.GetArrayLength() != 2)
                {
                    continue;
                }

                maneuvers.Add(new RouteManeuver(
                    new GeoPoint(location[1].GetDouble(), location[0].GetDouble()),
                    type,
                    Text(maneuver, "modifier"),
                    Text(step, "name") ?? string.Empty,
                    step.TryGetProperty("distance", out var distance) ? distance.GetDouble() : 0,
                    maneuver.TryGetProperty("exit", out var exit) ? exit.GetInt32() : null));
            }
        }

        return maneuvers;
    }

    private static string? Text(JsonElement element, string property) =>
        element.ValueKind == JsonValueKind.Object
        && element.TryGetProperty(property, out var value)
        && value.ValueKind == JsonValueKind.String
        && !string.IsNullOrWhiteSpace(value.GetString())
            ? value.GetString()
            : null;

    private static bool TryCoordinate(string? text, double limit, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
        && Math.Abs(value) <= limit;
}
