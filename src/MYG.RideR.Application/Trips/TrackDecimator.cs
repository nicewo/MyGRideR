namespace MYG.RideR.Application.Trips;

/// <summary>Uniform down-sampling of a track for drawing; first, last and one "must keep" index survive.</summary>
public static class TrackDecimator
{
    public const int DefaultMaxPoints = 600;

    /// <summary>Sorted, distinct indices into a list of <paramref name="count"/> items; at most <paramref name="maxPoints"/>.</summary>
    public static IReadOnlyList<int> Indices(int count, int maxPoints = DefaultMaxPoints, int keepIndex = -1)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxPoints, 3);

        if (count <= maxPoints)
            return Enumerable.Range(0, count).ToArray();

        var keep = keepIndex >= 0 && keepIndex < count;
        var slots = keep ? maxPoints - 1 : maxPoints;
        var step = (count - 1) / (double)(slots - 1);
        var set = new SortedSet<int>();
        for (var i = 0; i < slots; i++)
            set.Add((int)Math.Round(i * step));
        if (keep)
            set.Add(keepIndex);

        return set.ToArray();
    }

    public static IReadOnlyList<T> Decimate<T>(IReadOnlyList<T> items, int maxPoints = DefaultMaxPoints, int keepIndex = -1)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count <= maxPoints)
            return items;

        return Indices(items.Count, maxPoints, keepIndex).Select(i => items[i]).ToArray();
    }
}
