using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Queue;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>Answers other modules whether a work token still names the live claim (ADR-0022 decision 3): the item still holds the claim and its request remains live.</summary>
internal sealed class WorkLeases(WorkQueue queue, TimeProvider clock) : IWorkLeases
{
    public Task<bool> IsCurrentAsync(Guid itemId, int generation, CancellationToken cancellationToken) =>
        AgentAuthority.IsLiveClaimAsync(queue, clock, itemId, generation, cancellationToken);
}
