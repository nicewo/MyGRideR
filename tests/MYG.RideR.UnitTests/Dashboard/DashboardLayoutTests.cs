using MYG.RideR.Application.Dashboard;

namespace MYG.RideR.UnitTests.Dashboard;

public class DashboardLayoutTests
{
    [Theory]
    [InlineData(800, 360, true)]
    [InlineData(360, 800, false)]
    [InlineData(500, 500, false)]
    [InlineData(-1, -1, false)]
    [InlineData(800, 0, false)]
    public void IsLandscape_WhenWiderThanTall(double width, double height, bool expected) =>
        Assert.Equal(expected, DashboardLayout.IsLandscape(width, height));

    [Theory]
    [InlineData(800, 230, 222)] // 800x360 ekran: yükseklik sınırlar
    [InlineData(300, 280, 165)] // dar pencere: genişlik sınırlar
    [InlineData(800, 4, 0)]
    [InlineData(-1, -1, 0)]
    public void LandscapeGaugeDiameter_FitsBody(double width, double height, double expected) =>
        Assert.Equal(expected, DashboardLayout.LandscapeGaugeDiameter(width, height));

    [Theory]
    [InlineData(100, 160)]
    [InlineData(220, 220)]
    [InlineData(600, 260)]
    public void LandscapeMapHeight_IsClamped(double bodyHeight, double expected) =>
        Assert.Equal(expected, DashboardLayout.LandscapeMapHeight(bodyHeight));
}
