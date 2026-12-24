using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>Answers other modules whether a work token still names the live claim (ADR-0022 decision 3): the item is claimed and its stored generation matches.</summary>
internal sealed class WorkLeases(WorkQueue queue) : IWorkLeases
{
    public async Task<bool> IsCurrentAsync(Guid itemId, int generation, CancellationToken cancellationToken)
    {
        var item = await queue.GetAsync(new WorkItemId(itemId), cancellationToken);
        return item is { Status: WorkStatus.Claimed } && item.LeaseGeneration == generation;
    }
}
