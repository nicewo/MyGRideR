using MYG.RideR.Application.Dashboard;

namespace MYG.RideR.UnitTests.Dashboard;

public class KeepScreenOnPolicyTests
{
    [Theory]
    [InlineData(KeepScreenOnMode.Off, false, true, false)]
    [InlineData(KeepScreenOnMode.Off, true, true, false)]
    [InlineData(KeepScreenOnMode.WhileRecording, false, true, false)]
    [InlineData(KeepScreenOnMode.WhileRecording, true, true, true)]
    [InlineData(KeepScreenOnMode.WhileRecording, true, false, false)]
    [InlineData(KeepScreenOnMode.WithDashboard, false, true, true)]
    [InlineData(KeepScreenOnMode.WithDashboard, true, true, true)]
    [InlineData(KeepScreenOnMode.WithDashboard, true, false, false)]
    public void ShouldKeepOn_FollowsModeRecordingAndVisibility(
        KeepScreenOnMode mode, bool recording, bool inFront, bool expected) =>
        Assert.Equal(expected, KeepScreenOnPolicy.ShouldKeepOn(mode, recording, inFront));

    [Theory]
    [InlineData(0, KeepScreenOnMode.Off)]
    [InlineData(1, KeepScreenOnMode.WhileRecording)]
    [InlineData(2, KeepScreenOnMode.WithDashboard)]
    [InlineData(-1, KeepScreenOnMode.WhileRecording)]
    [InlineData(99, KeepScreenOnMode.WhileRecording)]
    public void Normalize_FallsBackToDefault(int stored, KeepScreenOnMode expected) =>
        Assert.Equal(expected, KeepScreenOnPolicy.Normalize(stored));

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, false)]
    public void BatteryNotice_IsShownOnceAndOnlyWhenRestricted(bool exempt, bool notified, bool expected) =>
        Assert.Equal(expected, BatteryRestriction.ShouldNotify(exempt, notified));

    [Fact]
    public void BatteryStatusText_DependsOnExemption()
    {
        Assert.Equal("Arka planda kayıt serbest", BatteryRestriction.StatusText(true));
        Assert.Equal("Arka planda kayıt kısıtlı olabilir", BatteryRestriction.StatusText(false));
    }
}
