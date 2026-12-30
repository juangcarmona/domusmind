using System.Net.Sockets;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

/// <summary>One execution's model-only conduit. The engine cannot use it to control the launcher.</summary>
[SupportedOSPlatform("linux")]
internal sealed class LauncherModelSocket : IDisposable
{
    private readonly Socket _listener = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
    private readonly string _nonce;
    private int _calls;
    private readonly int _maximumCalls;

    internal LauncherModelSocket(string path, string nonce, int maximumCalls = 4)
    {
        if (maximumCalls is not (4 or 8)) throw new ArgumentOutOfRangeException(nameof(maximumCalls));
        _nonce = nonce;
        _maximumCalls = maximumCalls;
        _listener.Bind(new UnixDomainSocketEndPoint(path));
        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead
            | UnixFileMode.GroupWrite | UnixFileMode.OtherRead | UnixFileMode.OtherWrite);
        _listener.Listen(1);
    }

    internal async Task RunAsync(Func<int, string, CancellationToken, Task<LocalModelReply>> forward, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            using var socket = await _listener.AcceptAsync(ct);
            if (UnixPeerIdentity.UserId(socket) != 10000) continue;
            await using var channel = new ExecutionChannel(new NetworkStream(socket, ownsSocket: false));
            using var bound = CancellationTokenSource.CreateLinkedTokenSource(ct);
            bound.CancelAfter(TimeSpan.FromSeconds(NodeExecutionProtocol.MaximumRuntimeSeconds));
            var bytes = await channel.ReadAsync(bound.Token);
            if (bytes is null || bytes.Length > 131072) throw new InvalidDataException("Model message is not bounded.");
            var request = JsonSerializer.Deserialize(bytes, LocalExecutionJson.Default.LocalModelRequest);
            var call = Interlocked.Increment(ref _calls);
            LocalModelReply reply;
            if (request is null || request.Nonce is not { Length: 64 }
                || !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(request.Nonce), Encoding.ASCII.GetBytes(_nonce))
                || request.Request?["model"]?.GetValue<string>() != NodeExecutionProtocol.ModelAlias
                || request.Request["stream"]?.GetValue<bool>() != false)
                reply = new(403, "{}");
            else if (call > _maximumCalls) reply = new(429, "{}");
            else reply = await forward(call, request.Request.ToJsonString(), bound.Token);
            if (reply.StatusCode is < 100 or > 599 || Encoding.UTF8.GetByteCount(reply.Body) > 131072)
                throw new InvalidDataException("Model reply is not bounded.");
            await channel.WriteAsync(JsonSerializer.SerializeToUtf8Bytes(reply, LocalExecutionJson.Default.LocalModelReply), bound.Token);
        }
    }

    public void Dispose() => _listener.Dispose();
}
