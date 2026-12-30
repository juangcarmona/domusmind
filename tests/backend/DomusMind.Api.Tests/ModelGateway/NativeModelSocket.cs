using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DomusMind.Api.Tests.Platform;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Api.Tests.ModelGateway;

/// <summary>Qualification-only model socket. Actual work token stays in this parent process.</summary>
[SupportedOSPlatform("linux")]
internal sealed class NativeModelSocket : IAsyncDisposable
{
    public string DirectoryPath { get; } = Path.Combine(Path.GetTempPath(), "domusmind-660-native-" + Guid.NewGuid().ToString("N"));
    public string SocketPath => Path.Combine(DirectoryPath, "model.sock");
    public string Nonce { get; } = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
    public ConcurrentQueue<(int ToolMessages, string Body)> Calls { get; } = new();
    public ConcurrentQueue<int> Statuses { get; } = new();
    private readonly CancellationTokenSource stop = new();
    private readonly Socket listener = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
    private Task? loop;

    public static NativeModelSocket Start(AgentApiHost core, string token, string model)
    {
        var bridge = new NativeModelSocket();
        Directory.CreateDirectory(bridge.DirectoryPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        bridge.listener.Bind(new UnixDomainSocketEndPoint(bridge.SocketPath));
        bridge.listener.Listen(4);
        File.SetUnixFileMode(bridge.SocketPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead
            | UnixFileMode.GroupWrite | UnixFileMode.OtherRead | UnixFileMode.OtherWrite);
        bridge.loop = bridge.RunAsync(core, token, model);
        return bridge;
    }

    private async Task RunAsync(AgentApiHost core, string token, string model)
    {
        while (!stop.IsCancellationRequested)
        {
            using var socket = await listener.AcceptAsync(stop.Token);
            if (UnixPeerIdentity.UserId(socket) != 10000) continue;
            await using var channel = new ExecutionChannel(new NetworkStream(socket, ownsSocket: false));
            var bytes = await channel.ReadAsync(stop.Token) ?? throw new IOException("Native model caller disconnected.");
            var incoming = JsonSerializer.Deserialize(bytes, LocalExecutionJson.Default.LocalModelRequest)
                ?? throw new InvalidDataException("Native model request missing.");
            var body = incoming.Request;
            LocalModelReply reply;
            if (incoming.Nonce != Nonce || body["model"]?.GetValue<string>() != NodeExecutionProtocol.ModelAlias || body["stream"]?.GetValue<bool>() != false)
                reply = new(403, "{}");
            else if (Calls.Count >= 4) reply = new(429, "{}");
            else
            {
                Calls.Enqueue((body["messages"]!.AsArray().Count(message => message?["role"]?.GetValue<string>() == "tool"), body.ToJsonString()));
                body["model"] = model;
                using var request = core.WithBearer(HttpMethod.Post, GatewayHost.ChatPath, token);
                request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
                using var response = await core.Client.SendAsync(request, stop.Token);
                reply = new((int)response.StatusCode, await response.Content.ReadAsStringAsync(stop.Token));
            }
            await channel.WriteAsync(JsonSerializer.SerializeToUtf8Bytes(reply, LocalExecutionJson.Default.LocalModelReply), stop.Token);
            Statuses.Enqueue(reply.StatusCode);
        }
    }

    public async ValueTask DisposeAsync()
    {
        stop.Cancel();
        listener.Dispose();
        if (loop is not null)
        {
            try { await loop; }
            catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException or SocketException) { }
        }
        stop.Dispose();
        if (Directory.Exists(DirectoryPath)) Directory.Delete(DirectoryPath, recursive: true);
    }
}
