using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Polling;

/// <summary>Outbound execution transport over the node's existing mTLS client. Models carry no work token.</summary>
public sealed partial class ExecutionCoreClient(HttpClient http)
{
    public async Task AdvertiseAsync(NodeExecutionAvailability value, CancellationToken ct)
    {
        using var request = Post(NodeExecutionProtocol.AvailabilityPath, JsonSerializer.Serialize(value, NodeExecutionJson.Default.NodeExecutionAvailability));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task<NodeExecutionDelivery> ClaimAsync(CancellationToken ct)
    {
        var poll = new NodeExecutionPoll(NodeExecutionProtocol.Version, NodeExecutionProtocol.Profile, NodeExecutionProtocol.EngineVersion);
        using var request = Post(NodeExecutionProtocol.ClaimPath, JsonSerializer.Serialize(poll, NodeExecutionJson.Default.NodeExecutionPoll));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        return await ReadAsync(response, NodeExecutionJson.Default.NodeExecutionDelivery, ct);
    }

    public async Task<NodeExecutionContinuation> RenewAsync(Guid id, NodeExecutionHeartbeat value, CancellationToken ct)
    {
        using var request = Post(Path(id, "heartbeat"), JsonSerializer.Serialize(value, NodeExecutionJson.Default.NodeExecutionHeartbeat));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        return await ReadAsync(response, NodeExecutionJson.Default.NodeExecutionContinuation, ct);
    }

    public async Task<NodeExecutionAcknowledgement> ReportAsync(Guid id, NodeExecutionEvent value, CancellationToken ct)
    {
        using var request = Post(Path(id, "events"), JsonSerializer.Serialize(value, NodeExecutionJson.Default.NodeExecutionEvent));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        return await ReadAsync(response, NodeExecutionJson.Default.NodeExecutionAcknowledgement, ct);
    }

    public async Task ArtifactAsync(Guid id, NodeExecutionArtifact value, CancellationToken ct)
    {
        using var request = Post(Path(id, "artifact"), JsonSerializer.Serialize(value, NodeExecutionJson.Default.NodeExecutionArtifact));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task StoppedAsync(Guid id, long generation, CancellationToken ct)
    {
        using var request = Post(Path(id, "stopped"), JsonSerializer.Serialize(new NodeExecutionStopped(generation), NodeExecutionJson.Default.NodeExecutionStopped));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task<NodeExecutionRecovery[]> RecoverAsync(Guid? id, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/node/execution/v1/recovery" + (id is null ? "" : "/" + id.Value.ToString("D")));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        return await ReadAsync(response, NodeExecutionJson.Default.NodeExecutionRecoveryArray, ct);
    }

    public async Task<LocalModelReply> ModelAsync(Guid id, NodeExecutionModelRequest value, CancellationToken ct)
    {
        using var request = Post(Path(id, "models"), JsonSerializer.Serialize(value, NodeExecutionJson.Default.NodeExecutionModelRequest));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        return new((int)response.StatusCode, Encoding.UTF8.GetString(await ReadBoundedAsync(response, ct)));
    }

    private static string Path(Guid id, string operation) => "/node/execution/v1/" + id.ToString("D") + "/" + operation;
    private static HttpRequestMessage Post(string path, string body) => new(HttpMethod.Post, path)
        { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, JsonTypeInfo<T> type, CancellationToken ct)
    {
        response.EnsureSuccessStatusCode();
        return JsonSerializer.Deserialize(await ReadBoundedAsync(response, ct), type) ?? throw new IOException("Execution response is missing.");
    }

    private static async Task<byte[]> ReadBoundedAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.Content.Headers.ContentLength > 131072) throw new IOException("Execution response exceeds its bound.");
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var buffer = new MemoryStream();
        var block = new byte[4096];
        int read;
        while ((read = await stream.ReadAsync(block, ct)) != 0)
        {
            if (buffer.Length + read > 131072) throw new IOException("Execution response exceeds its bound.");
            await buffer.WriteAsync(block.AsMemory(0, read), ct);
        }
        return buffer.ToArray();
    }
}
