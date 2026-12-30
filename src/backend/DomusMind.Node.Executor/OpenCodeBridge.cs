using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Runtime.Versioning;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

/// <summary>Private loopback SSE adaptation inside the network-none CLI namespace. Its only conduit is the model-only socket.</summary>
[SupportedOSPlatform("linux")]
internal sealed class OpenCodeBridge(string nonce, uint launcherUser, int maximumCalls = 4) : IDisposable
{
    private readonly HttpListener _listener = new();
    private int _requests;
    private int _lastStop;
    internal bool LastCompletionStopped => Volatile.Read(ref _lastStop) != 0;
    internal string Endpoint { get; private set; } = string.Empty;

    internal void Start()
    {
        var reservation = new TcpListener(IPAddress.Loopback, 0);
        reservation.Start();
        var port = ((IPEndPoint)reservation.LocalEndpoint).Port;
        reservation.Stop();
        Endpoint = $"http://127.0.0.1:{port}";
        _listener.Prefixes.Add(Endpoint + "/");
        _listener.Start();
    }

    internal async Task RunAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            var context = await _listener.GetContextAsync().WaitAsync(ct);
            await HandleAsync(context, ct);
        }
    }

    private async Task HandleAsync(HttpListenerContext context, CancellationToken ct)
    {
        var response = context.Response;
        try
        {
            if (context.Request.HttpMethod != "POST" || context.Request.Url?.AbsolutePath != "/v1/chat/completions"
                || context.Request.Headers["Authorization"] != "Bearer " + nonce)
            {
                response.StatusCode = 403;
                return;
            }
            Volatile.Write(ref _lastStop, 0);
            if (Interlocked.Increment(ref _requests) > maximumCalls) { response.StatusCode = 429; return; }
            var bytes = await ReadBoundedAsync(context.Request.InputStream, ct);
            if (JsonNode.Parse(bytes) is not JsonObject body || body["model"] is not JsonValue model
                || !model.TryGetValue<string>(out var name) || name != NodeExecutionProtocol.ModelAlias)
            {
                response.StatusCode = 400;
                return;
            }
            var streaming = body["stream"] is JsonValue stream && stream.TryGetValue<bool>(out var value) && value;
            body["stream"] = false;
            body.Remove("stream_options");
            using var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            await socket.ConnectAsync(new UnixDomainSocketEndPoint("/engine/model.sock"), ct);
            if (UnixPeerIdentity.UserId(socket) != launcherUser) throw new IOException("Model socket identity differs.");
            await using var channel = new ExecutionChannel(new NetworkStream(socket, ownsSocket: false));
            await channel.WriteAsync(JsonSerializer.SerializeToUtf8Bytes(new LocalModelRequest(nonce, body), LocalExecutionJson.Default.LocalModelRequest), ct);
            var replyBytes = await channel.ReadAsync(ct) ?? throw new IOException("Model channel closed.");
            var reply = JsonSerializer.Deserialize(replyBytes, LocalExecutionJson.Default.LocalModelReply)
                ?? throw new InvalidDataException("Model reply is malformed.");
            if (reply.StatusCode is < 100 or > 599 || reply.Body is null || Encoding.UTF8.GetByteCount(reply.Body) > 131072)
                throw new InvalidDataException("Model reply exceeds its bound.");
            response.StatusCode = reply.StatusCode;
            Volatile.Write(ref _lastStop, reply.StatusCode == 200 && ChatCompletionSse.IsTerminalText(reply.Body) ? 1 : 0);
            response.ContentType = streaming && reply.StatusCode == 200 ? "text/event-stream" : "application/json";
            var output = Encoding.UTF8.GetBytes(streaming && reply.StatusCode == 200 ? ChatCompletionSse.Encode(reply.Body) : reply.Body);
            response.ContentLength64 = output.Length;
            await response.OutputStream.WriteAsync(output, ct);
        }
        catch (Exception ex) when (ex is IOException or SocketException or JsonException or InvalidOperationException)
        {
            Volatile.Write(ref _lastStop, 0);
            response.StatusCode = 503;
        }
        finally
        {
            response.Close();
        }
    }

    private static async Task<byte[]> ReadBoundedAsync(Stream source, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[4096];
        int read;
        while ((read = await source.ReadAsync(chunk, ct)) != 0)
        {
            if (buffer.Length + read > 131072) throw new InvalidDataException("Model request exceeds its bound.");
            buffer.Write(chunk, 0, read);
        }
        return buffer.ToArray();
    }

    public void Dispose() => _listener.Close();
}
