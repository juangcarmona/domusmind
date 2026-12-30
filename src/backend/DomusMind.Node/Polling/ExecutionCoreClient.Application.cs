using System.Text.Json;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Polling;

public sealed partial class ExecutionCoreClient
{
    public async Task AdvertiseApplicationAsync(RepositoryApplicationAvailability value, CancellationToken ct)
    {
        using var request = Post("/node/application/v1/availability", JsonSerializer.Serialize(value, RepositoryApplicationJson.Default.RepositoryApplicationAvailability));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct); response.EnsureSuccessStatusCode();
    }
    public async Task<RepositoryApplicationDelivery> ClaimApplicationAsync(CancellationToken ct)
    {
        using var request = Post("/node/application/v1/claim", JsonSerializer.Serialize(new NodeExecutionPoll(1,
            RepositoryApplicationProtocol.Profile, RepositoryApplicationProtocol.Operation), NodeExecutionJson.Default.NodeExecutionPoll));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        return await ReadAsync(response, RepositoryApplicationJson.Default.RepositoryApplicationDelivery, ct);
    }
    public async Task<NodeExecutionRecovery[]> RecoverApplicationAsync(Guid? id, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/node/application/v1/recovery" + (id is null ? "" : "/" + id.Value.ToString("D")));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        return await ReadAsync(response, NodeExecutionJson.Default.NodeExecutionRecoveryArray, ct);
    }
    public async Task<RepositoryApplicationReceiptAccepted> ApplicationReceiptAsync(Guid id, RepositoryApplicationReceiptUpload value, CancellationToken ct)
    {
        using var request = Post("/node/application/v1/" + id.ToString("D") + "/receipt",
            JsonSerializer.Serialize(value, RepositoryApplicationJson.Default.RepositoryApplicationReceiptUpload));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        return await ReadAsync(response, RepositoryApplicationJson.Default.RepositoryApplicationReceiptAccepted, ct);
    }
}
