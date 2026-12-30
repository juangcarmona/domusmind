using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Skills;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>Answers the model endpoint and Knowledge for a live claim. Liveness is the derivation every agent call makes (lease, generation, cancellation, catalogue, requester) through <see cref="IAgentAuthority"/>, plus status claimed.</summary>
internal sealed class WorkModelCalls(WorkQueue queue, IAgentAuthority authority) : IWorkModelCalls
{
    public async Task<string?> RoutingOfAsync(Guid itemId, int generation, CancellationToken cancellationToken) =>
        await IsLiveAsync(itemId, generation, cancellationToken) ? await queue.EffectiveRoutingAsync(itemId, cancellationToken) : null;

    public async Task<bool> TryChargeCallAsync(Guid itemId, int generation, CancellationToken cancellationToken) =>
        await IsLiveAsync(itemId, generation, cancellationToken) && await queue.TryChargeCallAsync(itemId, generation, cancellationToken);

    public Task RecordTokensAsync(Guid itemId, int tokens, CancellationToken cancellationToken) =>
        queue.AddTokensAsync(itemId, tokens, cancellationToken);

    public async Task<bool> MarkDocumentDerivedAsync(Guid itemId, int generation, CancellationToken cancellationToken,
        IReadOnlyCollection<AgentDocumentVersion>? evidence = null) =>
        await IsLiveAsync(itemId, generation, cancellationToken) && await queue.MarkDocumentDerivedAsync(itemId, generation, cancellationToken, evidence);

    private async Task<bool> IsLiveAsync(Guid itemId, int generation, CancellationToken cancellationToken) =>
        (await authority.DeriveAsync(new WorkTokenSubject(itemId, generation), cancellationToken)).Principal is not null
        && await queue.GetAsync(new WorkItemId(itemId), cancellationToken) is { Status: WorkStatus.Claimed } item
        && item.Kind != RepositoryApplicationWork.Kind
        && (item.Kind != SkillWorkKinds.Decision || SkillWorkPayload.Read(item.Payload).Action != SkillActions.PreviewRollback);
}
