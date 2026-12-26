using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.KeepAlive;

namespace MYG.RideR.UnitTests.KeepAlive;

public class KeepAliveCoordinatorTests
{
    private const string Recording = KeepAliveCoordinator.RecordingText;
    private const string Sharing = KeepAliveCoordinator.SharingText;
    private const string Both = KeepAliveCoordinator.BothText;

    private readonly FakeHost _host = new();
    private readonly IRecordingKeepAlive _recording;
    private readonly IGroupKeepAlive _group;

    public KeepAliveCoordinatorTests()
    {
        var coordinator = new KeepAliveCoordinator(_host);
        _recording = coordinator;
        _group = coordinator;
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task EveryOrder_StartsOnceAndStopsWithTheLastReason(bool recordingFirst, bool recordingStopsFirst)
    {
        await (recordingFirst ? _recording.StartAsync() : _group.StartAsync());
        await (recordingFirst ? _group.StartAsync() : _recording.StartAsync());
        await (recordingStopsFirst ? _recording.StopAsync() : _group.StopAsync());
        Assert.DoesNotContain("stop", _host.Calls);
        await (recordingStopsFirst ? _group.StopAsync() : _recording.StopAsync());

        Assert.Equal(
            [
                "start " + (recordingFirst ? Recording : Sharing),
                "update " + Both,
                "update " + (recordingStopsFirst ? Sharing : Recording),
                "stop"
            ],
            _host.Calls);
    }

    [Fact]
    public async Task OneReason_CanStartAndStopRepeatedly()
    {
        await _group.StartAsync();
        await _group.StopAsync();
        await _recording.StartAsync();
        await _recording.StopAsync();

        Assert.Equal(["start " + Sharing, "stop", "start " + Recording, "stop"], _host.Calls);
    }

    [Fact]
    public async Task RepeatedCalls_DoNothing()
    {
        await _recording.StopAsync();
        await _group.StopAsync();
        Assert.Empty(_host.Calls);

        await _recording.StartAsync();
        await _recording.StartAsync();
        await _group.StopAsync();
        await _recording.StopAsync();
        await _recording.StopAsync();

        Assert.Equal(["start " + Recording, "stop"], _host.Calls);
    }

    [Fact]
    public async Task FailedStart_LeavesNoReasonBehind()
    {
        _host.FailStart = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => _group.StartAsync());
        await _group.StopAsync();
        Assert.Empty(_host.Calls);

        _host.FailStart = false;
        await _recording.StartAsync();

        Assert.Equal(["start " + Recording], _host.Calls);
    }

    [Fact]
    public async Task FailedUpdate_KeepsBothReasons()
    {
        await _recording.StartAsync();
        _host.FailUpdate = true;
        await _group.StartAsync();
        await _recording.StopAsync();
        Assert.DoesNotContain("stop", _host.Calls);

        await _group.StopAsync();

        Assert.Equal("stop", _host.Calls[^1]);
    }

    [Fact]
    public void SharingIsAlwaysSpelledOut() => Assert.Contains(Sharing, Both);

    private sealed class FakeHost : IKeepAliveHost
    {
        public List<string> Calls { get; } = [];
        public bool FailStart { get; set; }
        public bool FailUpdate { get; set; }

        public Task StartAsync(string notificationText, CancellationToken ct = default)
        {
            if (FailStart)
                throw new InvalidOperationException();
            Calls.Add("start " + notificationText);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(string notificationText, CancellationToken ct = default)
        {
            if (FailUpdate)
                throw new InvalidOperationException();
            Calls.Add("update " + notificationText);
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken ct = default)
        {
            Calls.Add("stop");
            return Task.CompletedTask;
        }
    }
}
