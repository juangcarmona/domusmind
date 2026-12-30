using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Skills;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Platform.Agents;

internal sealed class OperatorNodeOptions
{
    public const string Section = "Platform:Suricata";
    public Guid OwnerAccountId { get; set; }
    public Guid NodeId { get; set; }
    public Guid Revision { get; set; }
}

/// <summary>The configured owner/profile/node tuple is the first operator-owned agent instance (BR-OPERATOR-NODE-DIAGNOSIS).</summary>
internal sealed class OperatorNodeAdmission(IPlatformOperators operators, IOptionsSnapshot<OperatorNodeOptions> options,
    WorkQueue queue, TimeProvider clock, IOperatorNodeAccess? nodes = null)
{
    internal sealed record Payload(Guid Owner, Guid Node, Guid Revision, string Text);
    internal static string Write(Payload value) => JsonSerializer.Serialize(value);
    internal static Payload? Read(string payload)
    {
        try { return JsonSerializer.Deserialize<Payload>(payload); }
        catch (JsonException) { return null; }
    }

    public async Task<OperatorSuricataProfile?> ProfileAsync(Guid owner, CancellationToken ct)
    {
        var profile = options.Value;
        if (owner == Guid.Empty || !operators.IsOperator(owner) || profile.OwnerAccountId != owner
            || profile.Revision == Guid.Empty || profile.NodeId == Guid.Empty || nodes is null || !await nodes.CanReadAsync(profile.NodeId, ct))
            return null;
        var name = await nodes.NameAsync(profile.NodeId, ct);
        return name is null ? null : new(profile.Revision, profile.NodeId, OperatorNodeWork.Agent, name);
    }

    public async Task<AgentDerivation> AuthorizeAsync(WorkItem item, int generation, CancellationToken ct)
    {
        var payload = Read(item.Payload);
        if (item.Kind != OperatorNodeWork.Kind || item.Agent != OperatorNodeWork.Agent || item.Id.Value != item.RootId
            || item.Requester != payload?.Owner || payload is null || string.IsNullOrWhiteSpace(payload.Text)
            || item.CancelledAt is not null || item.LeaseGeneration != generation
            || item.Status is not (WorkStatus.Claimed or WorkStatus.Completed)
            || item.Status == WorkStatus.Claimed && (item.DeadlineAt <= clock.GetUtcNow() || (item.LeaseExpiresAt is not { } lease || lease <= clock.GetUtcNow()))
            || await ProfileAsync(payload.Owner, ct) is not { } current
            || current.NodeId != payload.Node || current.Revision != payload.Revision)
            return AgentDerivation.Refused(AgentRefusal.Forbidden);
        IReadOnlySet<string> tools = new HashSet<string>([OperatorNodeWork.ReadTool], StringComparer.Ordinal);
        return AgentDerivation.Allowed(new(item.Id.Value, generation, item.RootId, item.Agent, payload.Owner,
            new(item.RootId, payload.Owner, tools), tools, OperatorNodeWork.Kind, payload.Node));
    }

    public async Task<bool> AuthorizedAsync(Guid id, int generation, CancellationToken ct) =>
        await queue.GetAsync(new(id), ct) is { } item && (await AuthorizeAsync(item, generation, ct)).Principal is not null;
    public async Task<WorkItem?> OwnedAsync(Guid id, Guid owner, CancellationToken ct)
    {
        if (await ProfileAsync(owner, ct) is not { } profile) return null;
        var item = await queue.GetAsync(new(id), ct);
        return item is { Kind: OperatorNodeWork.Kind, Depth: 0 } && item.Requester == owner
            && Read(item.Payload) is { } payload && payload.Owner == owner
            && payload.Node == profile.NodeId && payload.Revision == profile.Revision ? item : null;
    }

}
