using MYG.RideR.Application.Groups;

namespace MYG.RideR.UnitTests.Groups;

public sealed class GroupFreshnessTests
{
    [Theory]
    [InlineData(0, GroupFreshnessState.Current)]
    [InlineData(45, GroupFreshnessState.Current)]
    [InlineData(45.1, GroupFreshnessState.Stale)]
    [InlineData(180, GroupFreshnessState.Stale)]
    [InlineData(180.1, GroupFreshnessState.Lost)]
    public void StateFor_UsesThresholds(double seconds, GroupFreshnessState expected) =>
        Assert.Equal(expected, GroupFreshness.StateFor(TimeSpan.FromSeconds(seconds)));

    [Theory]
    [InlineData(-5, "şimdi")]
    [InlineData(9, "şimdi")]
    [InlineData(10, "10 sn önce")]
    [InlineData(40, "40 sn önce")]
    [InlineData(60, "1 dk önce")]
    [InlineData(150, "2 dk önce")]
    [InlineData(7200, "2 sa önce")]
    public void AgeText_IsTurkish(double seconds, string expected) =>
        Assert.Equal(expected, GroupFreshness.AgeText(TimeSpan.FromSeconds(seconds)));
}
