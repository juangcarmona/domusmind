using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Platform.Queue;

namespace DomusMind.Modules.Platform.Agents;

internal sealed class RepositoryPreparationWorkAccess(WorkQueue queue) : IRepositoryPreparationWork
{
    public async Task<RepositoryPreparationWorkState?> ReadAsync(Guid rootWorkId, Guid preparationId, Guid ownerAccountId, CancellationToken ct)
    {
        var item = await queue.GetAsync(new(rootWorkId), ct);
        if (item is null || item.Kind != RepositoryPreparationWork.Kind || item.Requester != ownerAccountId || item.RootId != rootWorkId) return null;
        EnqueueRepositoryPreparation.Payload? payload;
        try { payload = JsonSerializer.Deserialize<EnqueueRepositoryPreparation.Payload>(item.Payload); }
        catch (JsonException) { return null; }
        return payload?.PreparationId == preparationId && payload.Owner == ownerAccountId
            ? new(item.Status, item.CancelledAt is not null, item.DeadlineAt, item.OutcomeCode) : null;
    }
}
