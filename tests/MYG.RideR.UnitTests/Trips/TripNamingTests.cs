using MYG.RideR.Application.Trips;

namespace MYG.RideR.UnitTests.Trips;

public sealed class TripNamingTests
{
    private static readonly DateTimeOffset Start = new(2026, 3, 5, 14, 7, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("  Tur  ", "Tur")]
    public void Normalize_TrimsAndTreatsEmptyAsNull(string? input, string? expected) =>
        Assert.Equal(expected, TripNaming.Normalize(input));

    [Fact]
    public void Normalize_CapsLength_WithoutSplittingSurrogatePairs()
    {
        Assert.Equal(new string('a', 60), TripNaming.Normalize(new string('a', 80)));
        Assert.Equal(new string('a', 59), TripNaming.Normalize(new string('a', 59) + "😀"));
    }

    [Fact]
    public void UnnamedTrip_UsesDateAsTitle()
    {
        Assert.Equal("05.03.2026 14:07", TripNaming.Title(null, Start));
        Assert.Equal("stats", TripNaming.Details(null, Start, "stats"));
    }

    [Fact]
    public void NamedTrip_UsesNameAsTitle_AndMovesDateToDetails()
    {
        Assert.Equal("Tur", TripNaming.Title("Tur", Start));
        Assert.Equal("05.03.2026 14:07 · stats", TripNaming.Details("Tur", Start, "stats"));
    }

    [Fact]
    public void DeleteConfirmation_IdentifiesTripAndWarns()
    {
        var text = TripNaming.DeleteConfirmation("Tur", Start, 12);

        Assert.Contains("Tur", text);
        Assert.Contains("05.03.2026 14:07", text);
        Assert.Contains(" km", text);
        Assert.Contains("geri alınamaz", text);
    }
}
