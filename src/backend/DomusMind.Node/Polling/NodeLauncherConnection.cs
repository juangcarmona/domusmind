using System.Net.Sockets;
using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Identity;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Polling;

/// <summary>Private fixed-launcher transport. Only this process retains the node's machine identity.</summary>
[SupportedOSPlatform("linux")]
public sealed class NodeLauncherConnection : IAsyncDisposable
{
    private readonly ExecutionChannel _channel;
    private NodeLauncherConnection(ExecutionChannel channel) => _channel = channel;

    public static async Task<NodeLauncherConnection> ConnectAsync(NodeExecutionConfiguration config, CancellationToken ct)
    {
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(ct);
        bound.CancelAfter(TimeSpan.FromSeconds(3));
        var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            await socket.ConnectAsync(new UnixDomainSocketEndPoint(config.LauncherSocketPath), bound.Token);
            if (UnixPeerIdentity.UserId(socket) != config.LauncherUserId) throw new IOException("Launcher OS identity differs.");
            return new(new ExecutionChannel(new NetworkStream(socket, ownsSocket: true)));
        }
        catch { socket.Dispose(); throw; }
    }

    public Task SendAsync(LocalExecutionMessage value, CancellationToken ct) => _channel.WriteAsync(
        JsonSerializer.SerializeToUtf8Bytes(value, LocalExecutionJson.Default.LocalExecutionMessage), ct);

    public async Task<LocalExecutionMessage> ReadAsync(CancellationToken ct)
    {
        var bytes = await _channel.ReadAsync(ct) ?? throw new IOException("Launcher connection was lost.");
        var value = JsonSerializer.Deserialize(bytes, LocalExecutionJson.Default.LocalExecutionMessage);
        return value is not null && value.Version == NodeExecutionProtocol.Version && value.Profile == NodeExecutionProtocol.Profile
            ? value : throw new IOException("Launcher protocol differs.");
    }

    public async ValueTask DisposeAsync() => await _channel.DisposeAsync();
}
