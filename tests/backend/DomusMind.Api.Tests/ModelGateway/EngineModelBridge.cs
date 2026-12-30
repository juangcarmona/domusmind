using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using DomusMind.Api.Tests.Platform;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

namespace DomusMind.Api.Tests.ModelGateway;

internal sealed record EngineModelCallShape(string Model, bool Stream, int ToolMessages);

/// <summary>Test-only private model socket. The container never receives the actual work token.</summary>
[SupportedOSPlatform("linux")]
internal sealed class EngineModelBridge : IAsyncDisposable
{
    public string DirectoryPath { get; } = Path.Combine(Path.GetTempPath(), "domusmind-659-" + Guid.NewGuid().ToString("N"));
    public string SocketPath => Path.Combine(DirectoryPath, "model.sock");
    public string Key { get; } = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
    public ConcurrentQueue<EngineModelCallShape> Calls { get; } = new();
    private WebApplication? app;

    public static async Task<EngineModelBridge> StartAsync(AgentApiHost core, string token, string model)
    {
        var bridge = new EngineModelBridge();
        try { await bridge.StartCoreSocketAsync(core, token, model); return bridge; }
        catch { await bridge.DisposeAsync(); throw; }
    }

    private async Task StartCoreSocketAsync(AgentApiHost core, string token, string model)
    {
        Directory.CreateDirectory(DirectoryPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(server => {
            server.Limits.MaxRequestBodySize = 2_000_000;
            server.ListenUnixSocket(SocketPath);
        });
        app = builder.Build();
        app.MapPost("/chat", async (HttpContext http) => {
            if (http.Request.Headers.Authorization != "Bearer " + Key) { http.Response.StatusCode = 403; return; }
            var body = await JsonNode.ParseAsync(http.Request.Body, cancellationToken: http.RequestAborted) as JsonObject;
            if (body?["model"]?.GetValue<string>() != model || body["stream"]?.GetValue<bool>() != false)
            { http.Response.StatusCode = 400; return; }
            var messages = body["messages"]!.AsArray();
            Calls.Enqueue(new(model, false, messages.Count(message => message?["role"]?.GetValue<string>() == "tool")));
            using var request = core.WithBearer(HttpMethod.Post, GatewayHost.ChatPath, token);
            request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
            using var response = await core.Client.SendAsync(request, http.RequestAborted);
            http.Response.StatusCode = (int)response.StatusCode;
            http.Response.ContentType = "application/json";
            await response.Content.CopyToAsync(http.Response.Body, http.RequestAborted);
        });
        await app.StartAsync();
        // The parent directory stays private; only the socket inode is mounted into this one container.
        File.SetUnixFileMode(SocketPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead
            | UnixFileMode.GroupWrite | UnixFileMode.OtherRead | UnixFileMode.OtherWrite);
    }

    public HttpClient Client()
    {
        var handler = new SocketsHttpHandler { ConnectCallback = async (_, ct) => {
            var socket = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.Unix, System.Net.Sockets.SocketType.Stream,
                System.Net.Sockets.ProtocolType.Unspecified);
            try { await socket.ConnectAsync(new System.Net.Sockets.UnixDomainSocketEndPoint(SocketPath), ct); return new System.Net.Sockets.NetworkStream(socket, ownsSocket: true); }
            catch { socket.Dispose(); throw; }
        } };
        var client = new HttpClient(handler) { BaseAddress = new Uri("http://qualification.test") };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Key);
        return client;
    }

    public async ValueTask DisposeAsync()
    {
        if (app is not null) { await app.StopAsync(); await app.DisposeAsync(); }
        if (Directory.Exists(DirectoryPath)) Directory.Delete(DirectoryPath, recursive: true);
    }
}
