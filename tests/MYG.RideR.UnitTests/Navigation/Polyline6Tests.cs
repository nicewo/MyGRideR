using MYG.RideR.Application.Navigation;

namespace MYG.RideR.UnitTests.Navigation;

public sealed class Polyline6Tests
{
    [Fact]
    public void Decodes_positive_and_negative_deltas()
    {
        // (38.5, -120.2), (40.7, -120.95), (43.252, -126.453) with six decimals.
        var points = Polyline6.Decode("_izlhA~rlgdF_{geC~ywl@_kwzCn`{nI");

        Assert.Equal(
            [new GeoPoint(38.5, -120.2), new GeoPoint(40.7, -120.95), new GeoPoint(43.252, -126.453)],
            points);
    }

    [Fact]
    public void Empty_text_gives_no_points() => Assert.Empty(Polyline6.Decode(string.Empty));

    [Theory]
    [InlineData("_izlhA")] // longitude missing
    [InlineData("_izlhA~rlg")] // cut inside a value
    [InlineData("  ")]
    public void Rejects_broken_text(string text) =>
        Assert.Throws<FormatException>(() => Polyline6.Decode(text));
}
