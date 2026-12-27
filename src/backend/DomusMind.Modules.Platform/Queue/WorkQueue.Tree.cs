using Microsoft.EntityFrameworkCore;
using Npgsql;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Persistence;

namespace DomusMind.Modules.Platform.Queue;

/// <summary>
/// The work tree of a request (ADR-0022 decision 5): the shared budget, idempotent delegation, cancellation of every part and
/// attribution. Every change is one conditional statement or one short transaction that locks the root row first.
/// </summary>
internal sealed partial class WorkQueue
{
    /// <summary>The key a delegation has in the unique idempotency index. It is scoped to the root, so two requests never meet.</summary>
    public static string DelegationKey(Guid rootId, string key) => $"{DelegationKeyPrefix(rootId)}{key}";

    private static string DelegationKeyPrefix(Guid rootId) => $"delegation:{rootId:N}:";

    /// <summary>Charges <paramref name="amount"/> to the request budget in one conditional UPDATE: it is admitted only if it fits, so concurrent parts cannot overspend.</summary>
    public async Task<bool> TrySpendAsync(Guid rootId, BudgetKind kind, int amount, CancellationToken ct)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(amount, 1);
        var (used, limit) = kind switch
        {
            BudgetKind.ModelCalls => ("model_calls_used", "model_calls_limit"),
            BudgetKind.Tokens => ("tokens_used", "tokens_limit"),
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
        await ReadyAsync(ct);
        await using var command = Command(
            $"UPDATE platform.work_budgets SET {used} = {used} + @n WHERE root_id = @root AND {used} + @n <= {limit}",
            P("n", amount), P("root", rootId));
        return await command.ExecuteNonQueryAsync(ct) == 1;
    }

    public async Task<BudgetState?> GetBudgetAsync(Guid rootId, CancellationToken ct)
    {
        await ReadyAsync(ct);
        await using var command = Command("""
            SELECT model_calls_limit, model_calls_used, tokens_limit, tokens_used, children_limit, children_used
            FROM platform.work_budgets WHERE root_id = @root
            """, P("root", rootId));
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct)
            ? new BudgetState(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetInt32(3), reader.GetInt32(4), reader.GetInt32(5))
            : null;
    }

    /// <summary>
    /// Creates the child of <paramref name="request"/> once. The root row is locked first so a cancel cannot slip between the
    /// liveness check and the insert; the unique key makes a repeat return the first child; the child spends one unit of the
    /// children budget in the same transaction, so a refused spend leaves nothing behind.
    /// </summary>
    public async Task<DelegationResult> DelegateAsync(DelegationRequest request, CancellationToken ct)
    {
        await ReadyAsync(ct);
        await using var own = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(ct) : null;
        var now = clock.GetUtcNow();

        if (Requests.AgentRequestPayload.FamilyIdOf(request.PayloadJson) is { } family)
        {
            await LockFamilyAdmissionAsync(family, ct);
            if (!await IsFamilyAgentAdmittedAsync(family, request.Agent, ct))
                return new DelegationResult(DelegationOutcome.AgentUnavailable);
        }

        RootRow? root;
        await using (var lockRoot = Command("""
            SELECT deadline_at, max_attempts, requester, routing, document_derived
            FROM platform.work_items
            WHERE id = @root AND status IN ('queued', 'claimed') AND cancelled_at IS NULL
            FOR UPDATE
            """, P("root", request.RootId)))
        await using (var reader = await lockRoot.ExecuteReaderAsync(ct))
        {
            root = await reader.ReadAsync(ct)
                ? new RootRow(reader.GetFieldValue<DateTimeOffset>(0), reader.GetInt32(1), reader.IsDBNull(2) ? null : reader.GetGuid(2), reader.GetString(3), reader.GetBoolean(4))
                : null;
        }

        return root is null || root.Deadline <= now
            ? new DelegationResult(DelegationOutcome.RootNotLive)
            : await InsertChildAsync(request, root, now, own, ct);
    }

    private sealed record RootRow(DateTimeOffset Deadline, int MaxAttempts, Guid? Requester, string Routing, bool DocumentDerived);

    private async Task<DelegationResult> InsertChildAsync(DelegationRequest request, RootRow root, DateTimeOffset now, Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? own, CancellationToken ct)
    {
        var childId = Guid.NewGuid();
        var key = DelegationKey(request.RootId, request.Key);
        await using (var insert = Command("""
            INSERT INTO platform.work_items
                (id, kind, agent, payload, status, attempts, max_attempts, deadline_at, lease_generation, idempotency_key, created_at, updated_at,
                 parent_id, root_id, depth, requester, routing, document_derived)
            VALUES (@id, 'agent-request', @agent, @payload, 'queued', 0, @max, @deadline, 0, @key, @now, @now,
                 @root, @root, 1, @requester, @routing, @doc)
            ON CONFLICT (idempotency_key) DO NOTHING
            RETURNING id
            """,
            P("id", childId), P("agent", request.Agent), Json("payload", request.PayloadJson), P("max", root.MaxAttempts),
            P("deadline", root.Deadline), P("key", key), P("now", now), P("root", request.RootId),
            new NpgsqlParameter("requester", (object?)root.Requester ?? DBNull.Value), P("routing", root.Routing), P("doc", root.DocumentDerived)))
        {
            if (await insert.ExecuteScalarAsync(ct) is null)
            {
                await using var existing = Command("SELECT id FROM platform.work_items WHERE idempotency_key = @key", P("key", key));
                var first = (Guid)(await existing.ExecuteScalarAsync(ct))!;
                if (own is not null) await own.CommitAsync(ct);
                return new DelegationResult(DelegationOutcome.Existing, first);
            }
        }

        int ordinal;
        await using (var spend = Command("""
            UPDATE platform.work_budgets SET children_used = children_used + 1
            WHERE root_id = @root AND children_used + 1 <= children_limit
            RETURNING children_used
            """, P("root", request.RootId)))
        {
            if (await spend.ExecuteScalarAsync(ct) is not int used)
            {
                // Under an ambient transaction nobody here may roll back, so the row inserted above is removed explicitly.
                await using (var undo = Command("DELETE FROM platform.work_items WHERE id = @id", P("id", childId))) await undo.ExecuteNonQueryAsync(ct);
                if (own is not null) await own.RollbackAsync(ct);
                return new DelegationResult(DelegationOutcome.BudgetExhausted);
            }

            ordinal = used;
        }

        await using (var contribution = Command("""
            INSERT INTO platform.work_contributions (id, root_id, child_id, ordinal, agent, part, created_at)
            VALUES (@id, @root, @child, @ordinal, @agent, @part, @now)
            """,
            P("id", Guid.NewGuid()), P("root", request.RootId), P("child", childId), P("ordinal", ordinal),
            P("agent", request.Agent), P("part", request.Part ?? $"part-{ordinal}"), P("now", now)))
        {
            await contribution.ExecuteNonQueryAsync(ct);
        }

        await using (var notify = Command($"SELECT {Notify}::text")) await notify.ExecuteScalarAsync(ct);
        if (own is not null) await own.CommitAsync(ct);
        return new DelegationResult(DelegationOutcome.Created, childId);
    }

    /// <summary>
    /// Cancels every live part of a request: queued parts become cancelled, running parts keep their row but every call they
    /// make is refused and the reaper ends them when their lease lapses. Returns false when nothing was live.
    /// </summary>
    public async Task<bool> CancelTreeAsync(Guid rootId, CancellationToken ct)
    {
        await ReadyAsync(ct);
        await using var own = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(ct) : null;
        var now = clock.GetUtcNow();

        // Lock the root first: a delegation holds this lock while it inserts, so the UPDATE below sees every child it created.
        await using (var lockRoot = Command("SELECT 1 FROM platform.work_items WHERE id = @root FOR UPDATE", P("root", rootId)))
            await lockRoot.ExecuteScalarAsync(ct);

        await using var command = Command("""
            UPDATE platform.work_items
            SET cancelled_at = @now, updated_at = @now,
                status = CASE WHEN status = 'queued' THEN 'cancelled' ELSE status END,
                outcome_code = CASE WHEN status = 'queued' THEN 'cancelled' ELSE outcome_code END,
                completed_at = CASE WHEN status = 'queued' THEN @now ELSE completed_at END
            WHERE root_id = @root AND cancelled_at IS NULL AND status IN ('queued', 'claimed')
            """, P("now", now), P("root", rootId));
        var changed = await command.ExecuteNonQueryAsync(ct) > 0;
        if (own is not null) await own.CommitAsync(ct);
        return changed;
    }

    internal async Task<List<AdultSpecialistContribution>> AdultSpecialistContributionsAsync(WorkItemId rootId, CancellationToken ct)
    {
        await ReadyAsync(ct);
        var specialists = AgentCatalogue.AdultChatSpecialists;
        return await (from part in db.WorkContributions.AsNoTracking()
                      join child in db.WorkItems.AsNoTracking() on part.ChildId equals child.Id
                      where part.RootId == rootId && specialists.Contains(part.Agent)
                      select new AdultSpecialistContribution(part.Agent, child.Status == WorkStatus.Completed))
            .Distinct().ToListAsync(ct);
    }

    internal sealed record AdultSpecialistContribution(string Agent, bool Completed);

    /// <summary>The parts of a request in the order they were delegated. The status comes from the child item.</summary>
    public async Task<IReadOnlyList<Contribution>> ContributionsAsync(Guid rootId, CancellationToken ct)
    {
        await ReadyAsync(ct);
        var prefix = DelegationKeyPrefix(rootId);
        await using var command = Command("""
            SELECT c.child_id, w.idempotency_key, c.agent, c.part, w.status, w.cancelled_at IS NOT NULL, w.outcome::text
            FROM platform.work_contributions c
            JOIN platform.work_items w ON w.id = c.child_id
            WHERE c.root_id = @root
            ORDER BY c.ordinal
            """, P("root", rootId));
        await using var reader = await command.ExecuteReaderAsync(ct);
        var parts = new List<Contribution>();
        while (await reader.ReadAsync(ct))
        {
            var stored = reader.GetString(1);
            parts.Add(new Contribution(
                reader.GetGuid(0), stored.StartsWith(prefix, StringComparison.Ordinal) ? stored[prefix.Length..] : stored,
                reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.GetBoolean(5), reader.IsDBNull(6) ? null : reader.GetString(6)));
        }

        return parts;
    }
}
