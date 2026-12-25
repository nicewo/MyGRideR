namespace MYG.RideR.Application.Navigation;

/// <summary>Decoder for encoded polylines with 6 decimal places (OSRM <c>geometries=polyline6</c>).</summary>
public static class Polyline6
{
    private const double Factor = 1e6;

    /// <exception cref="FormatException">The text is truncated or not a polyline.</exception>
    public static IReadOnlyList<GeoPoint> Decode(string encoded)
    {
        ArgumentNullException.ThrowIfNull(encoded);

        var points = new List<GeoPoint>();
        var index = 0;
        long latitude = 0;
        long longitude = 0;

        while (index < encoded.Length)
        {
            latitude += NextValue(encoded, ref index);
            longitude += NextValue(encoded, ref index);

            var point = new GeoPoint(latitude / Factor, longitude / Factor);
            if (Math.Abs(point.Latitude) > 90 || Math.Abs(point.Longitude) > 180)
                throw new FormatException("Polyline coordinate out of range.");

            points.Add(point);
        }

        return points;
    }

    private static long NextValue(string encoded, ref int index)
    {
        long result = 0;
        var shift = 0;
        int chunk;
        do
        {
            if (index >= encoded.Length || shift > 30)
                throw new FormatException("Truncated or invalid polyline.");

            chunk = encoded[index++] - 63;
            if (chunk is < 0 or > 63)
                throw new FormatException("Invalid polyline character.");

            result |= (long)(chunk & 0x1F) << shift;
            shift += 5;
        }
        while (chunk >= 0x20);

        return (result & 1) != 0 ? ~(result >> 1) : result >> 1;
    }
}
