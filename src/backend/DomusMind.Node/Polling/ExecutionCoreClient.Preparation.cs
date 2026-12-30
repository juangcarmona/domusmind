using System.Text.Json;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Polling;

public sealed partial class ExecutionCoreClient
{
    public async Task AdvertiseRepositoryAsync(RepositoryWorkspaceAvailability value, CancellationToken ct)
    {
        using var request = Post("/node/preparation/v1/availability", JsonSerializer.Serialize(value, RepositoryPreparationJson.Default.RepositoryWorkspaceAvailability));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task<RepositoryPreparationDelivery> ClaimRepositoryAsync(CancellationToken ct)
    {
        var poll = new NodeExecutionPoll(1, RepositoryPreparationProtocol.Profile, NodeExecutionProtocol.EngineVersion);
        using var request = Post("/node/preparation/v1/claim", JsonSerializer.Serialize(poll, NodeExecutionJson.Default.NodeExecutionPoll));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        return await ReadAsync(response, RepositoryPreparationJson.Default.RepositoryPreparationDelivery, ct);
    }

    public async Task<NodeExecutionRecovery[]> RecoverRepositoryAsync(Guid? id, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/node/preparation/v1/recovery" + (id is null ? "" : "/" + id.Value.ToString("D")));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        return await ReadAsync(response, NodeExecutionJson.Default.NodeExecutionRecoveryArray, ct);
    }

    public async Task<RepositoryArtifactAccepted> RepositoryArtifactAsync(Guid id, RepositoryArtifactUpload value, CancellationToken ct)
    {
        using var request = Post("/node/preparation/v1/" + id.ToString("D") + "/artifact", JsonSerializer.Serialize(value, RepositoryPreparationJson.Default.RepositoryArtifactUpload));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        return await ReadAsync(response, RepositoryPreparationJson.Default.RepositoryArtifactAccepted, ct);
    }
}
