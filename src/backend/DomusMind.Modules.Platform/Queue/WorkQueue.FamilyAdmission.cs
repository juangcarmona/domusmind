using System.Data.Common;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using Npgsql;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Requests;
using DomusMind.Modules.Platform.Triggers;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Queue;

internal sealed partial class WorkQueue
{
    // BR-STOPPING-AGENTS: household work admission. This switch stays internal until the remaining
    // family entry points and notifications use the same lifecycle.
    private static string FamilyAgentKey(Guid family, string agent) => $"native.disabled:{family:N}:{agent}";
    private static string HouseholdPersonalAgentKey(Guid family) => $"personal-agent.household-stop:{family:N}";
    private static string HouseholdExecutionKey(Guid family) => $"personal-agent.household-run:{family:N}";
    private static string AdmissionLockKey(Guid family) => $"native.family-admission:{family:N}";
    private const string AdmissionLockSql = "SELECT pg_advisory_xact_lock(hashtextextended(@key, 0))";

    public async Task<WorkItemId?> EnqueueFamilyRequestAsync(Guid family, EnqueueRequest request, CancellationToken ct)
    {
        await ReadyAsync(ct);
        await using var tx = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(ct) : null;
        await LockFamilyAdmissionAsync(family, ct);
        if (!await IsFamilyAgentAdmittedAsync(family, request.Agent, ct)) return null;

        var item = await EnqueueAsync(request, ct);
        if (tx is not null) await tx.CommitAsync(ct);
        return item;
    }

    internal async Task LockFamilyAdmissionAsync(Guid family, CancellationToken ct)
    {
        // Acquire before any work-tree row lock. Admission and revocation commit in one order across core processes.
        await using var command = Command(AdmissionLockSql, P("key", AdmissionLockKey(family)));
        await command.ExecuteNonQueryAsync(ct);
    }

    internal async Task<IReadOnlyList<FamilyAgentModel>> ReadFamilyAgentAvailabilityAsync(Guid family, CancellationToken ct)
    {
        var agents = AgentCatalogue.GetFamilyAgents();
        var keys = agents.Select(agent => FamilyAgentKey(family, agent.Id)).ToArray();
        var disabled = await db.Settings.AsNoTracking().Where(row => keys.Contains(row.Key) && row.Value == "on")
            .Select(row => row.Key).ToListAsync(ct);
        var owlDisabled = disabled.Contains(FamilyAgentKey(family, AgentRequestPayload.DefaultAgent));
        return [.. agents.Select(agent => agent with { Enabled = !owlDisabled && !disabled.Contains(FamilyAgentKey(family, agent.Id)) })];
    }

    internal static async Task<bool> LockHouseholdProposalDecisionAsync(Guid family, DbTransaction transaction, CancellationToken ct)
    {
        if (transaction is not NpgsqlTransaction { Connection: { } connection } active)
            throw new InvalidOperationException("A household proposal decision requires an open Core transaction.");

        await using var fence = new NpgsqlCommand(AdmissionLockSql, connection, active);
        fence.Parameters.Add(P("key", AdmissionLockKey(family)));
        await fence.ExecuteNonQueryAsync(ct);

        await using var current = new NpgsqlCommand(
            "SELECT NOT EXISTS (SELECT 1 FROM platform.settings WHERE key = @key AND value = 'on')", connection, active);
        current.Parameters.Add(P("key", FamilyAgentKey(family, AgentRequestPayload.DefaultAgent)));
        return await current.ExecuteScalarAsync(ct) is true;
    }

    internal async Task<bool> IsFamilyAgentAdmittedAsync(Guid family, string agent, CancellationToken ct)
    {
        var owl = FamilyAgentKey(family, AgentRequestPayload.DefaultAgent);
        var selected = FamilyAgentKey(family, agent);
        return !await db.Settings.AsNoTracking().AnyAsync(row => (row.Key == owl || row.Key == selected) && row.Value == "on", ct);
    }

    private Task<bool> IsHouseholdPersonalWorkStoppedAsync(Guid family, CancellationToken ct) =>
        db.Settings.AsNoTracking().AnyAsync(row => row.Key == HouseholdPersonalAgentKey(family) && row.Value == "on", ct);

    private async Task<Guid?> ReadHouseholdExecutionAsync(Guid family, CancellationToken ct)
    {
        var key = HouseholdExecutionKey(family);
        var stored = await db.Settings.AsNoTracking().Where(row => row.Key == key)
            .Select(row => row.Value).SingleOrDefaultAsync(ct);
        // The household ID is the first execution authorization. Older backups of a household before its first
        // settings entry always reopen the same authorization, which a later stop permanently retires.
        return stored is null ? family : Guid.TryParseExact(stored, "D", out var id) && id != Guid.Empty ? id : null;
    }

    internal async Task<Guid?> ReadOpenHouseholdExecutionAsync(Guid family, CancellationToken ct)
    {
        if (retirement is null || await IsHouseholdPersonalWorkStoppedAsync(family, ct)
            || await ReadHouseholdExecutionAsync(family, ct) is not { } authorization
            || await retirement.IsHouseholdExecutionRetiredAsync(authorization, ct) is not false)
            return null;

        return authorization;
    }

    internal async Task CancelPersonalAgentWorkAsync(Guid family, Guid? agentId, CancellationToken ct)
    {
        await using var cancel = Command("""
            UPDATE platform.work_items
            SET cancelled_at = @now, updated_at = @now, status = 'cancelled',
                outcome_code = 'cancelled', completed_at = @now, lease_expires_at = NULL
            WHERE kind = @kind AND payload->>'householdId' = @family
                AND (@all OR agent = @agent) AND status IN ('queued', 'claimed') AND cancelled_at IS NULL
            """,
            P("now", clock.GetUtcNow()), P("kind", PersonalAgentWork.Kind), P("family", family.ToString("D")),
            P("all", agentId is null), P("agent", agentId?.ToString("D") ?? string.Empty));
        await cancel.ExecuteNonQueryAsync(ct);
    }

    internal async Task<bool> SetNativeFamilyAgentsDisabledAsync(Guid family, IReadOnlyList<string> agents, bool disabled, Guid actor,
        CancellationToken ct, bool includePersonalAgents = false)
    {
        if (agents.Count == 0 || agents.Any(agent => AgentCatalogue.Find(agent) is null))
            throw new ArgumentException("Unknown family agent.", nameof(agents));
        await ReadyAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockFamilyAdmissionAsync(family, ct);
        var recorded = !includePersonalAgents || await SetHouseholdExecutionAsync(family, disabled, actor, ct);
        if (!disabled && !recorded) return false;
        var keys = agents.Select(agent => FamilyAgentKey(family, agent)).Distinct();
        if (includePersonalAgents) keys = keys.Append(HouseholdPersonalAgentKey(family));
        var now = clock.GetUtcNow();
        await using (var setting = Command("""
            INSERT INTO platform.settings (key, value, updated_at, updated_by)
            SELECT selected.key, @value, @now, @actor FROM unnest(@keys) AS selected(key)
            ON CONFLICT (key) DO UPDATE SET value = EXCLUDED.value, updated_at = EXCLUDED.updated_at, updated_by = EXCLUDED.updated_by
            """, P("keys", keys.ToArray()), P("value", disabled ? "on" : "off"), P("now", now), P("actor", actor)))
        {
            await setting.ExecuteNonQueryAsync(ct);
        }

        if (disabled)
        {
            // Other queue paths lock the root before mutating its children.
            await using (var roots = Command("""
                SELECT w.id FROM platform.work_items w
                WHERE w.parent_id IS NULL AND (
                    w.kind IN (@kind, @telegram) AND w.payload->>'familyId' = @family
                    OR w.kind = @trigger AND EXISTS (
                        SELECT 1 FROM platform.trigger_occurrences o WHERE o.work_item_id = w.id AND o.household_id = @scope))
                ORDER BY w.id FOR UPDATE
                """, P("kind", AgentRequestPayload.Kind), P("telegram", TelegramPlanningWork.Kind),
                P("trigger", TriggerRunPayload.Kind), P("family", family.ToString("D")), P("scope", family)))
            {
                await roots.ExecuteNonQueryAsync(ct);
            }

            await using var cancel = Command("""
                UPDATE platform.work_items
                SET cancelled_at = @now, updated_at = @now, status = 'cancelled',
                    outcome_code = 'cancelled', completed_at = @now, lease_expires_at = NULL
                WHERE (@all OR agent = ANY(@agents)) AND status IN ('queued', 'claimed') AND cancelled_at IS NULL AND (
                    kind IN (@kind, @telegram) AND payload->>'familyId' = @family
                    OR kind = @trigger AND EXISTS (
                        SELECT 1 FROM platform.trigger_occurrences o
                        WHERE o.work_item_id = work_items.id AND o.household_id = @scope))
                """, P("kind", AgentRequestPayload.Kind), P("telegram", TelegramPlanningWork.Kind),
                P("trigger", TriggerRunPayload.Kind), P("family", family.ToString("D")), P("scope", family), P("now", now),
                P("all", agents.Contains(AgentRequestPayload.DefaultAgent)), P("agents", agents.ToArray()));
            await cancel.ExecuteNonQueryAsync(ct);
            if (includePersonalAgents) await CancelPersonalAgentWorkAsync(family, null, ct);
        }

        await tx.CommitAsync(ct);
        return recorded;
    }

    private async Task<bool> SetHouseholdExecutionAsync(Guid family, bool stopped, Guid actor, CancellationToken ct)
    {
        if (retirement is null || await ReadHouseholdExecutionAsync(family, ct) is not { } authorization)
            return false;
        if (stopped) return await retirement.RetireHouseholdExecutionAsync(authorization, ct);

        // A restart after a failed stop registration retires the old authorization first as well.
        if (await ReadOpenHouseholdExecutionAsync(family, ct) is not null) return true;
        if (!await retirement.RetireHouseholdExecutionAsync(authorization, ct)) return false;
        await using var write = Command("""
            INSERT INTO platform.settings (key, value, updated_at, updated_by)
            VALUES (@key, @value, @now, @actor)
            ON CONFLICT (key) DO UPDATE SET value = EXCLUDED.value, updated_at = EXCLUDED.updated_at, updated_by = EXCLUDED.updated_by
            """, P("key", HouseholdExecutionKey(family)), P("value", Guid.NewGuid().ToString("D")), P("now", clock.GetUtcNow()), P("actor", actor));
        await write.ExecuteNonQueryAsync(ct);
        return true;
    }
}
