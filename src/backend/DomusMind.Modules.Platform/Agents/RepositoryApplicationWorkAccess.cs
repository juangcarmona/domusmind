using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Platform.Queue;

namespace DomusMind.Modules.Platform.Agents;

internal sealed class RepositoryApplicationWorkAccess(WorkQueue queue) : IRepositoryApplicationWork
{
    public async Task<RepositoryApplicationWorkState?> ReadAsync(Guid rootWorkId, Guid applicationId, Guid ownerAccountId, CancellationToken ct)
    {
        var item = await queue.GetAsync(new(rootWorkId), ct);
        if (item is null || item.Kind != RepositoryApplicationWork.Kind || item.Requester != ownerAccountId || item.RootId != rootWorkId) return null;
        EnqueueRepositoryApplication.Payload? payload;
        try { payload = JsonSerializer.Deserialize<EnqueueRepositoryApplication.Payload>(item.Payload); }
        catch (JsonException) { return null; }
        return payload?.ApplicationId == applicationId && payload.Owner == ownerAccountId
            ? new(item.Status, item.CancelledAt is not null, item.DeadlineAt) : null;
    }
}
