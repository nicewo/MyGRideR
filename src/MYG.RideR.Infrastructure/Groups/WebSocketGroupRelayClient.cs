using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.Groups;

namespace MYG.RideR.Infrastructure.Groups;

/// <summary>Relay connection of docs/GroupRide.md. Never logs: codes, names and positions pass through here.</summary>
public sealed class WebSocketGroupRelayClient(GroupRelayOptions options) : IGroupRelayClient, IDisposable
{
    private const int MaxIncomingBytes = 16 * 1024;
    private const int QuotaErrorCode = 1027;
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan KeepAlive = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan KeepAliveTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(2);

    private readonly HttpClient _http = new()
    {
        Timeout = ConnectTimeout,
        MaxResponseContentBufferSize = MaxIncomingBytes
    };

    private readonly SemaphoreSlim _sendGate = new(1, 1);
    private Connection? _connection;

    public event Action<string>? MessageReceived;

    public event Action<GroupRelayFailure>? Disconnected;

    public async Task<GroupCreateResult> CreateAsync(CancellationToken cancellationToken = default)
    {
        if (options.BaseUri is not { } baseUri)
            return Failed(GroupError.Disabled);

        try
        {
            using var response = await _http.PostAsync(Endpoint(baseUri, "v1/groups"), null, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (response.StatusCode == HttpStatusCode.Created)
            {
                return GroupCode.TryNormalize(ReadString(body, "code"), out var code)
                    ? new GroupCreateResult(code)
                    : Failed(GroupError.Unknown);
            }

            if (IsUnavailable(response.StatusCode) || body.Contains($"error code: {QuotaErrorCode}"))
                return Failed(GroupError.Disabled);

            return Failed(ReadString(body, "err") switch
            {
                "disabled" => GroupError.Disabled,
                "full" => GroupError.Full,
                "version" => GroupError.Version,
                _ => null
            });
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Failed(null);
        }

        static GroupCreateResult Failed(GroupError? error) => new(null, new GroupRelayFailure(error));
    }

    public async Task<GroupRelayFailure?> ConnectAsync(string code, CancellationToken cancellationToken = default)
    {
        await CloseAsync();
        if (options.BaseUri is not { } baseUri)
            return new GroupRelayFailure(GroupError.Disabled);

        var address = new UriBuilder(Endpoint(baseUri, $"v1/groups/{Uri.EscapeDataString(code)}/ws"));
        address.Scheme = baseUri.Scheme == Uri.UriSchemeHttps ? "wss" : "ws";
        address.Port = baseUri.IsDefaultPort ? -1 : baseUri.Port;

        var socket = new ClientWebSocket();
        socket.Options.KeepAliveInterval = KeepAlive;
        socket.Options.KeepAliveTimeout = KeepAliveTimeout;
        socket.Options.CollectHttpResponseDetails = true;

        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(ConnectTimeout);
            await socket.ConnectAsync(address.Uri, timeout.Token);
        }
        catch (Exception ex) when (ex is WebSocketException or HttpRequestException or IOException
            or OperationCanceledException)
        {
            // The body of a refused upgrade cannot be read, only its status.
            var status = socket.HttpStatusCode;
            socket.Dispose();
            cancellationToken.ThrowIfCancellationRequested();
            return new GroupRelayFailure(IsUnavailable(status) ? GroupError.Disabled : null);
        }

        var connection = new Connection(socket);
        _connection = connection;
        connection.Receiving = Task.Run(() => ReceiveAsync(connection));
        return null;
    }

    public async Task<bool> SendAsync(string message, CancellationToken cancellationToken = default)
    {
        var connection = _connection;
        if (connection is null)
            return false;

        try
        {
            await _sendGate.WaitAsync(cancellationToken);
            try
            {
                if (connection.Socket.State != WebSocketState.Open)
                    return false;

                await connection.Socket.SendAsync(
                    Encoding.UTF8.GetBytes(message), WebSocketMessageType.Text, true, cancellationToken);
                return true;
            }
            finally
            {
                _sendGate.Release();
            }
        }
        catch (Exception ex) when (ex is WebSocketException or IOException or ObjectDisposedException
            or InvalidOperationException or OperationCanceledException)
        {
            return false;
        }
    }

    public async Task CloseAsync()
    {
        var connection = Interlocked.Exchange(ref _connection, null);
        if (connection is null)
            return;

        connection.Closing = true;
        try
        {
            using var timeout = new CancellationTokenSource(CloseTimeout);
            if (connection.Socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
                await connection.Socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, timeout.Token);
            await connection.Receiving.WaitAsync(timeout.Token);
        }
        catch (Exception ex) when (ex is WebSocketException or IOException or ObjectDisposedException
            or InvalidOperationException or OperationCanceledException)
        {
            // The other side is gone; cancelling below ends the receive loop.
        }

        connection.Cancellation.Cancel();
        await connection.Receiving;
        connection.Socket.Dispose();
    }

    public void Dispose()
    {
        var connection = Interlocked.Exchange(ref _connection, null);
        if (connection is not null)
        {
            connection.Closing = true;
            connection.Cancellation.Cancel();
            connection.Socket.Dispose();
        }

        _http.Dispose();
    }

    private async Task ReceiveAsync(Connection connection)
    {
        var buffer = new byte[4096];
        using var message = new MemoryStream();
        try
        {
            while (true)
            {
                var result = await connection.Socket.ReceiveAsync(buffer.AsMemory(), connection.Cancellation.Token);
                if (result.MessageType == WebSocketMessageType.Close)
                    break;

                if (message.Length + result.Count > MaxIncomingBytes)
                {
                    connection.Socket.Abort();
                    break;
                }

                message.Write(buffer, 0, result.Count);
                if (!result.EndOfMessage)
                    continue;

                if (result.MessageType == WebSocketMessageType.Text && !connection.Closing)
                    MessageReceived?.Invoke(Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length));
                message.SetLength(0);
            }
        }
        catch (Exception)
        {
            // Broken or cancelled connection (or a faulty handler): reported below.
        }

        if (!connection.Closing)
            Disconnected?.Invoke(new GroupRelayFailure());
    }

    private static Uri Endpoint(Uri baseUri, string path) => new($"{baseUri.AbsoluteUri.TrimEnd('/')}/{path}");

    private static bool IsUnavailable(HttpStatusCode status) => status is HttpStatusCode.TooManyRequests
        or HttpStatusCode.ServiceUnavailable || (int)status == QuotaErrorCode;

    private static string? ReadString(string body, string name)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty(name, out var value)
                && value.ValueKind == JsonValueKind.String
                    ? value.GetString()
                    : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed class Connection(ClientWebSocket socket)
    {
        public ClientWebSocket Socket { get; } = socket;
        public CancellationTokenSource Cancellation { get; } = new();
        public Task Receiving { get; set; } = Task.CompletedTask;
        public volatile bool Closing;
    }
}
