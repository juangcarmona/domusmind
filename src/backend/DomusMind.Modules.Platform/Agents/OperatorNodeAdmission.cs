using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Operation.Contracts;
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
    public Guid IsolatedRevision { get; set; }
    public Guid RepositoryRevision { get; set; }
    public Guid ApplicationRevision { get; set; }
}

/// <summary>The configured owner/profile/node tuple is the first operator-owned agent instance (BR-OPERATOR-NODE-DIAGNOSIS).</summary>
internal sealed partial class OperatorNodeAdmission(IPlatformOperators operators, IOptionsMonitor<OperatorNodeOptions> options,
    WorkQueue queue, TimeProvider clock, IOperatorNodeAccess? nodes = null, IOperatorNodeExecutionAccess? executions = null,
    IRepositoryOperatorProfile? repositoryProfile = null, IRepositoryPreparationAuthority? repositoryAuthority = null,
    IRepositoryApplicationProfile? applicationProfile = null, IRepositoryApplicationAuthority? applicationAuthority = null)
{
    internal sealed record Payload(Guid Owner, Guid Node, Guid Revision, string Text);
    internal static string Write(Payload value) => JsonSerializer.Serialize(value);
    internal static Payload? Read(string payload)
    {
        try { return JsonSerializer.Deserialize<Payload>(payload); }
        catch (JsonException) { return null; }
    }

    public async Task<OperatorSuricataProfile?> ProfileAsync(Guid owner, CancellationToken ct, bool isolated = false)
    {
        var profile = options.CurrentValue;
        var revision = isolated ? profile.IsolatedRevision : profile.Revision;
        if (owner == Guid.Empty || !operators.IsOperator(owner) || profile.OwnerAccountId != owner
            || revision == Guid.Empty || profile.NodeId == Guid.Empty || nodes is null || !await nodes.CanReadAsync(profile.NodeId, ct)
            || isolated && (executions is null || !await executions.CanExecuteAsync(profile.NodeId, ct)))
            return null;
        var name = await nodes.NameAsync(profile.NodeId, ct);
        return name is null ? null : new(revision, profile.NodeId, OperatorNodeWork.Agent, name);
    }

    public async Task<AgentDerivation> AuthorizeAsync(WorkItem item, int generation, CancellationToken ct)
    {
        if (item.Kind == RepositoryPreparationWork.Kind) return await AuthorizePreparationAsync(item, generation, ct);
        if (item.Kind == RepositoryApplicationWork.Kind) return await AuthorizeApplicationAsync(item, generation, ct);
        var payload = Read(item.Payload);
        var isolated = item.Kind == IsolatedNodeWork.Kind;
        if (item.Kind is not (OperatorNodeWork.Kind or IsolatedNodeWork.Kind) || item.Agent != OperatorNodeWork.Agent || item.Id.Value != item.RootId
            || item.Requester != payload?.Owner || payload is null || string.IsNullOrWhiteSpace(payload.Text)
            || isolated && payload.Text.Length > 4096
            || isolated && item.Routing != WorkRouting.LocalOnly
            || item.CancelledAt is not null || item.LeaseGeneration != generation
            || item.Status is not (WorkStatus.Claimed or WorkStatus.Completed)
            || item.Status == WorkStatus.Claimed && (item.DeadlineAt <= clock.GetUtcNow() || (item.LeaseExpiresAt is not { } lease || lease <= clock.GetUtcNow()))
            || await ProfileAsync(payload.Owner, ct, isolated) is not { } current
            || current.NodeId != payload.Node || current.Revision != payload.Revision)
            return AgentDerivation.Refused(AgentRefusal.Forbidden);
        IReadOnlySet<string> tools = new HashSet<string>([isolated ? IsolatedNodeWork.Tool : OperatorNodeWork.ReadTool], StringComparer.Ordinal);
        return AgentDerivation.Allowed(new(item.Id.Value, generation, item.RootId, item.Agent, payload.Owner,
            new(item.RootId, payload.Owner, tools), tools, item.Kind, payload.Node, item.DeadlineAt, payload.Text));
    }

    public async Task<bool> AuthorizedAsync(Guid id, int generation, CancellationToken ct) =>
        await queue.GetAsync(new(id), ct) is { } item && (await AuthorizeAsync(item, generation, ct)).Principal is not null;
    public async Task<WorkItem?> OwnedAsync(Guid id, Guid owner, CancellationToken ct, bool isolated = false)
    {
        if (await ProfileAsync(owner, ct, isolated) is not { } profile) return null;
        var item = await queue.GetAsync(new(id), ct);
        return item is { Depth: 0 } && item.Kind == (isolated ? IsolatedNodeWork.Kind : OperatorNodeWork.Kind) && item.Requester == owner
            && Read(item.Payload) is { } payload && payload.Owner == owner
            && payload.Node == profile.NodeId && payload.Revision == profile.Revision ? item : null;
    }

}
