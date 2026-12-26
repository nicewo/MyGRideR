using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.Groups;
using MYG.RideR.Infrastructure.Groups;

namespace MYG.RideR.UnitTests.Groups;

public sealed class WebSocketGroupRelayClientTests : IDisposable
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly WebSocketGroupRelayClient _client;

    public WebSocketGroupRelayClientTests()
    {
        _listener.Start();
        var port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        _client = new WebSocketGroupRelayClient(new GroupRelayOptions { Address = $"http://127.0.0.1:{port}" });
    }

    public void Dispose()
    {
        _client.Dispose();
        _listener.Stop();
    }

    private async Task<(NetworkStream Stream, string Request)> AcceptAsync()
    {
        var stream = (await _listener.AcceptTcpClientAsync().WaitAsync(Wait)).GetStream();
        var request = new StringBuilder();
        var one = new byte[1];
        while (!request.ToString().EndsWith("\r\n\r\n"))
        {
            await stream.ReadExactlyAsync(one);
            request.Append((char)one[0]);
        }

        return (stream, request.ToString());
    }

    private static Task RespondAsync(NetworkStream stream, string status, string body) =>
        stream.WriteAsync(Encoding.ASCII.GetBytes(
            $"HTTP/1.1 {status}\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n{body}")).AsTask();

    private async Task<WebSocket> UpgradeAsync()
    {
        var (stream, request) = await AcceptAsync();
        var key = request.Split("\r\n").Single(l => l.StartsWith("Sec-WebSocket-Key:")).Split(':')[1].Trim();
        var accept = Convert.ToBase64String(SHA1.HashData(
            Encoding.ASCII.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
        await stream.WriteAsync(Encoding.ASCII.GetBytes(
            "HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n"
            + $"Sec-WebSocket-Accept: {accept}\r\n\r\n"));
        return WebSocket.CreateFromStream(stream, true, null, TimeSpan.Zero);
    }

    [Theory]
    [InlineData("201 Created", """{"code":"K7M4P2QX","exp":1900000000}""", "K7M4P2QX", null)]
    [InlineData("503 Service Unavailable", """{"err":"disabled"}""", null, GroupError.Disabled)]
    [InlineData("429 Too Many Requests", "error code: 1027", null, GroupError.Disabled)]
    [InlineData("500 Internal Server Error", "oops", null, null)]
    public async Task Create_ReadsTheAnswer(string status, string body, string? code, GroupError? error)
    {
        var create = _client.CreateAsync();
        var (stream, _) = await AcceptAsync();
        await RespondAsync(stream, status, body);

        var result = await create.WaitAsync(Wait);

        Assert.Equal(code, result.Code);
        Assert.Equal(error, result.Failure?.Error);
    }

    [Fact]
    public async Task Connect_ReportsAnExhaustedQuota()
    {
        var connect = _client.ConnectAsync("K7M4P2QX");
        var (stream, _) = await AcceptAsync();
        await RespondAsync(stream, "429 Too Many Requests", "");

        Assert.Equal(new GroupRelayFailure(GroupError.Disabled), await connect.WaitAsync(Wait));
    }

    [Fact]
    public async Task Messages_AreJoinedAndLimited()
    {
        var received = new TaskCompletionSource<string>();
        var lost = new TaskCompletionSource<GroupRelayFailure>();
        _client.MessageReceived += received.SetResult;
        _client.Disconnected += lost.SetResult;

        var connect = _client.ConnectAsync("K7M4P2QX");
        using var server = await UpgradeAsync();
        Assert.Null(await connect.WaitAsync(Wait));

        await server.SendAsync("ab"u8.ToArray(), WebSocketMessageType.Text, false, default);
        await server.SendAsync("cd"u8.ToArray(), WebSocketMessageType.Text, true, default);
        Assert.Equal("abcd", await received.Task.WaitAsync(Wait));

        await server.SendAsync(new byte[16 * 1024 + 1], WebSocketMessageType.Text, true, default);
        Assert.Null((await lost.Task.WaitAsync(Wait)).Error);
        Assert.False(await _client.SendAsync("x"));
    }

    [Fact]
    public async Task Close_RaisesNoEvent()
    {
        var events = 0;
        _client.Disconnected += _ => events++;
        var connect = _client.ConnectAsync("K7M4P2QX");
        using var server = await UpgradeAsync();
        await connect.WaitAsync(Wait);

        await _client.CloseAsync().WaitAsync(Wait);

        Assert.Equal(0, events);
    }
}
