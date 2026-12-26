namespace MYG.RideR.Application.Groups;

public enum GroupFreshnessState
{
    Current,
    Stale,
    Lost
}

/// <summary>How old another rider's position is.</summary>
public static class GroupFreshness
{
    public static readonly TimeSpan CurrentLimit = TimeSpan.FromSeconds(45);
    public static readonly TimeSpan StaleLimit = TimeSpan.FromMinutes(3);
    private static readonly TimeSpan NowLimit = TimeSpan.FromSeconds(10);

    public static GroupFreshnessState StateFor(TimeSpan age) =>
        age <= CurrentLimit ? GroupFreshnessState.Current
        : age <= StaleLimit ? GroupFreshnessState.Stale
        : GroupFreshnessState.Lost;

    public static string AgeText(TimeSpan age)
    {
        if (age < NowLimit)
            return "şimdi";
        if (age < TimeSpan.FromMinutes(1))
            return $"{(int)age.TotalSeconds} sn önce";
        if (age < TimeSpan.FromHours(1))
            return $"{(int)age.TotalMinutes} dk önce";

        return $"{(int)age.TotalHours} sa önce";
    }
}
