using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>The admission boundary for personal work. Shared household-agent tools and grants cannot confer access here.</summary>
internal sealed class PersonalAgentWorkAdmission(
    PlatformDbContext db, IUserFamilyAccessReader access, IHouseholdReader members, WorkQueue queue, PersonalAgentRetirement retirement, TimeProvider clock)
{
    internal sealed record StoredRequest(Guid AgentId, Guid Revision, Guid HouseholdId, Guid MemberId, Guid OwnerAccountId,
        Guid ConversationId, Guid ExecutionAuthorizationId, Guid HouseholdExecutionId, string Text);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    internal static string Write(StoredRequest request) => JsonSerializer.Serialize(request, Json);

    internal sealed record ClaimInput(PersonalAgentInput Input, string[] Tools);

    public async Task<ClaimInput?> InputAsync(WorkLease lease, CancellationToken ct)
    {
        if (lease.Id.Value != lease.RootId || Read(lease.Agent, lease.PayloadJson) is not { } request)
            return null;

        var definition = await ResolveAsync(request, false, ct);
        if (definition is null) return null;

        var tools = PersonalAgentTypes.Tools(definition.AgentType, definition.DisclosedChildDraft);
        PersonalAgentCivilTime? civilTime = null;
        if (tools.Contains(GmailTools.Search))
        {
            var settings = await members.GetSettingsAsync(request.HouseholdId, ct);
            var zone = settings?.TimeZoneId is { } zoneId && TimeZoneInfo.TryFindSystemTimeZoneById(zoneId, out var found)
                ? found : TimeZoneInfo.Utc;
            var now = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone);
            civilTime = new(DateOnly.FromDateTime(now.DateTime), zone.Id, settings?.FirstDayOfWeek);
        }

        return new ClaimInput(new PersonalAgentInput(definition.Name, definition.Purpose, request.Text, civilTime), tools);
    }

    public async Task<AgentDerivation> AuthorizeAsync(WorkItem item, int generation, CancellationToken ct)
    {
        if (item.Id.Value != item.RootId || Read(item.Agent, item.Payload) is not { } request
            || await ResolveAsync(request, false, ct) is not { } definition)
            return AgentDerivation.Refused(AgentRefusal.Forbidden);

        var tools = PersonalAgentTypes.Tools(definition.AgentType, definition.DisclosedChildDraft).ToHashSet(StringComparer.Ordinal);
        return AgentDerivation.Allowed(new AgentPrincipal(item.Id.Value, generation, item.RootId, item.Agent, request.OwnerAccountId,
            new RequestGrant(item.RootId, request.OwnerAccountId, tools), tools, PersonalAgentWork.Kind));
    }

    public async Task<LeaseResult> CompleteAsync(WorkItemId id, int generation, string outcome, CancellationToken ct)
    {
        if (await queue.GetAsync(id, ct) is not { Kind: PersonalAgentWork.Kind } item
            || item.Id.Value != item.RootId || Read(item.Agent, item.Payload) is not { } request)
            return LeaseResult.Stale;

        // Definition editing and deletion use the same PostgreSQL row. An invalidation winning that row first
        // invalidates this generation before the answer can commit.
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await queue.LockFamilyAdmissionAsync(request.HouseholdId, ct);
        if (await ResolveAsync(request, true, ct) is null) return LeaseResult.Stale;

        var completed = await queue.CompleteAsync(id, generation, outcome, ct);
        await tx.CommitAsync(ct);
        return completed;
    }

    private async Task<PersonalAgentDraft?> ResolveAsync(StoredRequest request, bool lockDefinition, CancellationToken ct)
    {
        if (await access.GetFamilyIdForUserAsync(request.OwnerAccountId, ct) != request.HouseholdId)
            return null;

        // Lookup for UPDATE serializes with the definition revision written by owner edits. No entity is attached to
        // this request's context: a current revision and ownership have to be established again on every call.
        var query = lockDefinition
            ? db.PersonalAgentDrafts.FromSqlInterpolated($"""
                SELECT * FROM platform.personal_agent_drafts WHERE "Id" = {request.AgentId} FOR UPDATE
                """)
            : db.PersonalAgentDrafts;
        var definition = await query.AsNoTracking().SingleOrDefaultAsync(draft => draft.Id == request.AgentId, ct);
        if (definition is null || definition.Paused || definition.Revision != request.Revision || definition.ActiveRevision != request.Revision
            || definition.HouseholdId != request.HouseholdId || definition.MemberId != request.MemberId
            || definition.OwnerAccountId != request.OwnerAccountId
            || definition.ExecutionAuthorizationId != request.ExecutionAuthorizationId)
            return null;

        if (await members.FindMemberByAccountAsync(request.HouseholdId, request.OwnerAccountId, ct) is not { Role: "Adult" or "Child" } current
            || current.Id != definition.MemberId || definition.DisclosedChildDraft != (current.Role == "Child")
            || await access.GetFamilyIdForUserAsync(request.OwnerAccountId, ct) != request.HouseholdId
            || await retirement.IsRetiredAsync(definition.Id, ct) is not false
            || await retirement.IsRevisionRetiredAsync(definition.Revision, ct) is not false
            || await retirement.IsExecutionRetiredAsync(request.ExecutionAuthorizationId, ct) is not false
            || await queue.ReadOpenHouseholdExecutionAsync(request.HouseholdId, ct) != request.HouseholdExecutionId)
            return null;
        return definition;
    }

    internal static StoredRequest? Read(string agent, string payload)
    {
        try
        {
            var parsed = JsonSerializer.Deserialize<StoredRequest>(payload, Json);
            if (parsed is null || parsed.AgentId == Guid.Empty || parsed.Revision == Guid.Empty
                || parsed.HouseholdId == Guid.Empty || parsed.MemberId == Guid.Empty
                || parsed.OwnerAccountId == Guid.Empty || parsed.ConversationId != parsed.AgentId
                || parsed.ExecutionAuthorizationId == Guid.Empty || parsed.HouseholdExecutionId == Guid.Empty
                || !string.Equals(agent, parsed.AgentId.ToString("D"), StringComparison.Ordinal)
                || string.IsNullOrWhiteSpace(parsed.Text))
                return null;
            return parsed;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
