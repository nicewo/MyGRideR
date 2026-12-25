using MYG.RideR.Application.Dashboard;

namespace MYG.RideR.UnitTests.Dashboard;

public sealed class GpsStatusPolicyTests
{
    [Fact]
    public void PermissionDenied_ShowsPermissionMessageInDanger()
    {
        var display = GpsStatusPolicy.Resolve(GpsBlockReason.PermissionDenied, GpsQuality.NoFix, TimeSpan.Zero);

        Assert.Equal(new GpsStatusDisplay("Konum izni yok", GpsStatusLevel.Danger), display);
    }

    [Fact]
    public void LocationOff_ShowsLocationOffInDanger()
    {
        var display = GpsStatusPolicy.Resolve(GpsBlockReason.LocationOff, GpsQuality.NoFix, TimeSpan.Zero);

        Assert.Equal(new GpsStatusDisplay("Konum kapalı", GpsStatusLevel.Danger), display);
    }

    [Fact]
    public void BlockReason_TakesPrecedenceOverSearchTime()
    {
        var display = GpsStatusPolicy.Resolve(GpsBlockReason.LocationOff, GpsQuality.NoFix, TimeSpan.FromMinutes(5));

        Assert.Equal("Konum kapalı", display.Text);
    }

    [Fact]
    public void NoFix_ShortlySearching_ShowsSearchingInWarningNotDanger()
    {
        var display = GpsStatusPolicy.Resolve(GpsBlockReason.None, GpsQuality.NoFix, TimeSpan.Zero);

        Assert.Equal(new GpsStatusDisplay("Uydu aranıyor", GpsStatusLevel.Warning), display);
    }

    [Theory]
    [InlineData(59)]
    [InlineData(60)]
    public void NoFix_UpToSixtySeconds_StillSearching(int seconds)
    {
        var display = GpsStatusPolicy.Resolve(GpsBlockReason.None, GpsQuality.NoFix, TimeSpan.FromSeconds(seconds));

        Assert.Equal("Uydu aranıyor", display.Text);
    }

    [Fact]
    public void NoFix_LongerThanSixtySeconds_ShowsWeakSignal()
    {
        var display = GpsStatusPolicy.Resolve(GpsBlockReason.None, GpsQuality.NoFix, TimeSpan.FromSeconds(61));

        Assert.Equal(new GpsStatusDisplay("Sinyal zayıf, açık alana çık", GpsStatusLevel.Warning), display);
    }

    [Fact]
    public void Good_ShowsGoodInSuccess()
    {
        var display = GpsStatusPolicy.Resolve(GpsBlockReason.None, GpsQuality.Good, TimeSpan.FromMinutes(5));

        Assert.Equal(new GpsStatusDisplay("GPS iyi", GpsStatusLevel.Good), display);
    }

    [Theory]
    [InlineData(GpsQuality.Fair)]
    [InlineData(GpsQuality.Poor)]
    public void FairOrPoor_ShowsWeakGpsInWarning(GpsQuality quality)
    {
        var display = GpsStatusPolicy.Resolve(GpsBlockReason.None, quality, TimeSpan.Zero);

        Assert.Equal(new GpsStatusDisplay("GPS zayıf", GpsStatusLevel.Warning), display);
    }
}
