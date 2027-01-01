using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Agents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using Npgsql;
using NpgsqlTypes;

namespace DomusMind.Modules.Platform.Queue;

/// <summary>
/// The durable work queue (ADR-0018). Every state change is one SQL statement that filters on the lease generation
/// and the status, so concurrent callers and a restart cannot corrupt an item. A statement joins the transaction
/// already open on the context, so a caller can enqueue in the same transaction as its own change. Payload and
/// outcome text are parameters and are never logged.
/// </summary>
internal sealed partial class WorkQueue(PlatformDbContext db, TimeProvider clock, IOptions<WorkQueueOptions> options,
    IOptions<AgentBudgetOptions> budget, PersonalAgentRetirement? retirement = null)
{
    private const string Notify = "pg_notify('platform_work', '')";

    // A terminal root and its unfinished parts close in the same statement (ADR-0022 decision 5).
    private const string StopUnfinishedParts = """
        UPDATE platform.work_items part
        SET status = 'cancelled', cancelled_at = @now, outcome_code = 'cancelled',
            completed_at = @now, updated_at = @now, lease_expires_at = NULL, claimed_by = NULL
        FROM changed root
        WHERE root.parent_id IS NULL AND root.status IN ('completed', 'failed')
            AND part.parent_id = root.id AND part.status IN ('queued', 'claimed') AND part.cancelled_at IS NULL
        """;

    private const string LiveParent = """
        (item.parent_id IS NULL OR EXISTS (
            SELECT 1 FROM platform.work_items root
            WHERE root.id = item.parent_id AND root.status IN ('queued', 'claimed')
                AND root.cancelled_at IS NULL AND root.deadline_at > @now))
        """;

    private TimeSpan Lease => options.Value.LeaseDuration;

    /// <summary>Queues an item and wakes long-poll waiters when the transaction commits. A repeated idempotency key returns the first item.</summary>
    public async Task<WorkItemId> EnqueueAsync(EnqueueRequest request, CancellationToken ct)
    {
        await ReadyAsync(ct);
        var now = clock.GetUtcNow();
        var id = request.WorkId is { } fixedId
            ? fixedId != Guid.Empty ? new WorkItemId(fixedId) : throw new ArgumentException("A fixed work identity must be nonempty.")
            : WorkItemId.New();
        await using var insert = Command($"""
            WITH ins AS (
                INSERT INTO platform.work_items
                    (id, kind, agent, payload, status, attempts, max_attempts, deadline_at, lease_generation, idempotency_key, created_at, updated_at,
                     root_id, requester, routing)
                VALUES (@id, @kind, @agent, @payload, 'queued', 0, @max, @deadline, 0, @key, @now, @now, @id, @requester, @routing)
                ON CONFLICT (idempotency_key) DO NOTHING
                RETURNING id),
            bud AS (
                INSERT INTO platform.work_budgets
                    (root_id, model_calls_limit, model_calls_used, tokens_limit, tokens_used, children_limit, children_used)
                SELECT id, @calls, 0, @tokens, 0, @children, 0 FROM ins)
            SELECT id, {Notify}::text FROM ins
            """,
            P("id", id.Value), P("kind", request.Kind), P("agent", request.Agent),
            Json("payload", request.PayloadJson), P("max", request.MaxAttempts),
            P("deadline", request.DeadlineAt), P("key", request.IdempotencyKey), P("now", now),
            new NpgsqlParameter("requester", (object?)(request.Requester ?? Requests.AgentRequestPayload.RequestedBy(request.PayloadJson)) ?? DBNull.Value),
            P("routing", request.Routing),
            P("calls", budget.Value.ModelCalls), P("tokens", budget.Value.Tokens), P("children", budget.Value.Children));
        await using (var reader = await insert.ExecuteReaderAsync(ct))
        {
            if (await reader.ReadAsync(ct)) return new WorkItemId(reader.GetGuid(0));
        }

        await using var existing = Command("SELECT id FROM platform.work_items WHERE idempotency_key = @key", P("key", request.IdempotencyKey));
        var existingId = (Guid)(await existing.ExecuteScalarAsync(ct))!;
        if (request.WorkId is { } requestedId && requestedId != existingId)
            throw new InvalidOperationException("The fixed work identity does not match the idempotency key.");
        return new WorkItemId(existingId);
    }

    /// <summary>Claims the oldest queued item that is not past its deadline. Rows another claimer holds are skipped, so claimers never wait on each other.</summary>
    public async Task<WorkLease?> ClaimAsync(string claimedBy, CancellationToken ct,
        string? kind = null, TimeSpan? leaseDuration = null)
    {
        await ReadyAsync(ct);
        var now = clock.GetUtcNow();
        await using var command = Command($"""
            UPDATE platform.work_items
            SET status = 'claimed', attempts = attempts + 1, lease_generation = lease_generation + 1,
                lease_expires_at = @until, claimed_by = @by, outcome_code = NULL, updated_at = @now
            WHERE id = (
                SELECT item.id FROM platform.work_items item
                WHERE item.status = 'queued' AND item.deadline_at > @now AND item.cancelled_at IS NULL
                    AND ((@kind IS NULL AND item.kind <> @indexKind) OR item.kind = @kind)
                    AND {LiveParent}
                ORDER BY item.created_at, item.id
                FOR UPDATE OF item SKIP LOCKED
                LIMIT 1)
            RETURNING id, kind, agent, payload::text, lease_generation, attempts, max_attempts, deadline_at, lease_expires_at, root_id
            """,
            P("until", now + (leaseDuration ?? Lease)), P("by", claimedBy), P("now", now),
            new NpgsqlParameter("kind", NpgsqlDbType.Text) { Value = (object?)kind ?? DBNull.Value },
            P("indexKind", KnowledgeIndexWork.Kind));
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;
        return new WorkLease(
            new WorkItemId(reader.GetGuid(0)), reader.GetString(1), reader.GetString(2), reader.GetString(3),
            reader.GetInt32(4), reader.GetInt32(5), reader.GetInt32(6),
            reader.GetFieldValue<DateTimeOffset>(7), reader.GetFieldValue<DateTimeOffset>(8), reader.GetGuid(9));
    }

    /// <summary>Renews the lease of the current claim.</summary>
    public async Task<LeaseResult> HeartbeatAsync(WorkItemId id, int generation, CancellationToken ct)
    {
        await ReadyAsync(ct);
        var now = clock.GetUtcNow();
        await using var command = Command($"""
            UPDATE platform.work_items item SET lease_expires_at = @until, updated_at = @now
            WHERE id = @id AND lease_generation = @gen AND status = 'claimed' AND cancelled_at IS NULL
                AND {LiveParent}
            """,
            P("until", now + Lease), P("now", now), P("id", id.Value), P("gen", generation));
        return await command.ExecuteNonQueryAsync(ct) == 1 ? LeaseResult.Applied : LeaseResult.Stale;
    }

    /// <summary>Records the outcome of the current claim. Repeating the call for the same generation changes nothing.</summary>
    public async Task<LeaseResult> CompleteAsync(WorkItemId id, int generation, string outcomeJson, CancellationToken ct)
    {
        await ReadyAsync(ct);
        var now = clock.GetUtcNow();
        await using var command = Command($"""
            WITH changed AS (
                UPDATE platform.work_items item
                SET status = 'completed', outcome_code = NULL, outcome = @outcome, lease_expires_at = NULL, completed_at = @now, updated_at = @now
                WHERE id = @id AND lease_generation = @gen AND status = 'claimed' AND cancelled_at IS NULL
                    AND {LiveParent}
                RETURNING id, parent_id, status),
            stopped AS ({StopUnfinishedParts})
            SELECT id FROM changed
            """,
            Json("outcome", outcomeJson), P("now", now), P("id", id.Value), P("gen", generation));
        if (await command.ExecuteScalarAsync(ct) is Guid) return LeaseResult.Applied;

        var current = await ReadStateAsync(id, ct);
        return current is { Status: WorkStatus.Completed } && current.Generation == generation ? LeaseResult.AlreadyApplied : LeaseResult.Stale;
    }

    /// <summary>
    /// Reports a failed run. A retryable failure returns the item to the queue while attempts remain and the deadline has not
    /// passed; otherwise the item is failed with <paramref name="code"/>. Repeating the call for the same generation and code changes nothing.
    /// </summary>
    public async Task<LeaseResult> FailAsync(WorkItemId id, int generation, string code, bool retryable, string? outcomeJson, CancellationToken ct)
    {
        await ReadyAsync(ct);
        var now = clock.GetUtcNow();
        await using var command = Command($"""
            WITH changed AS (
                UPDATE platform.work_items item
                SET status = CASE WHEN @retry AND attempts < max_attempts AND deadline_at > @now THEN 'queued' ELSE 'failed' END,
                    outcome_code = @code, outcome = @outcome, lease_expires_at = NULL, claimed_by = NULL, updated_at = @now,
                    completed_at = CASE WHEN @retry AND attempts < max_attempts AND deadline_at > @now THEN NULL ELSE @now END
                WHERE id = @id AND lease_generation = @gen AND status = 'claimed' AND cancelled_at IS NULL
                    AND {LiveParent}
                RETURNING id, parent_id, status),
            stopped AS ({StopUnfinishedParts})
            SELECT CASE WHEN status = 'queued' THEN {Notify}::text END FROM changed
            """,
            P("retry", retryable), P("now", now), P("code", code), Json("outcome", outcomeJson),
            P("id", id.Value), P("gen", generation));
        await using (var reader = await command.ExecuteReaderAsync(ct))
        {
            if (await reader.ReadAsync(ct)) return LeaseResult.Applied;
        }

        var current = await ReadStateAsync(id, ct);
        var repeated = current is not null && current.Generation == generation && current.OutcomeCode == code
            && current.Status is WorkStatus.Failed or WorkStatus.Queued;
        return repeated ? LeaseResult.AlreadyApplied : LeaseResult.Stale;
    }

    /// <summary>
    /// One reaper pass. Items past their deadline expire as agents_unavailable; claims whose lease ran out go back to the
    /// queue while attempts remain, else fail as lease_lost. Run it on a timer; it is safe to run in more than one process.
    /// </summary>
    public async Task<ReapResult> ReapAsync(CancellationToken ct)
    {
        await ReadyAsync(ct);
        var now = clock.GetUtcNow();
        var expired = await CountAsync("""
            WITH r AS (
                UPDATE platform.work_items
                SET status = 'expired', outcome_code = 'agents_unavailable', lease_expires_at = NULL, claimed_by = NULL, completed_at = @now, updated_at = @now
                WHERE status IN ('queued', 'claimed') AND deadline_at <= @now
                RETURNING id)
            SELECT count(*) FROM r
            """, now, ct);
        var requeued = await CountAsync("""
            WITH r AS (
                UPDATE platform.work_items
                SET status = 'queued', outcome_code = 'lease_lost', lease_expires_at = NULL, claimed_by = NULL, updated_at = @now
                WHERE status = 'claimed' AND lease_expires_at <= @now AND attempts < max_attempts AND cancelled_at IS NULL
                RETURNING id)
            SELECT count(*) FROM r
            """, now, ct);
        if (requeued > 0) await SignalAsync(ct);
        var lostRoots = await CountAsync($"""
            WITH changed AS (
                UPDATE platform.work_items
                SET status = 'failed', outcome_code = 'lease_lost', lease_expires_at = NULL, completed_at = @now, updated_at = @now
                WHERE parent_id IS NULL AND status = 'claimed' AND lease_expires_at <= @now
                    AND attempts >= max_attempts AND cancelled_at IS NULL
                RETURNING id, parent_id, status),
            stopped AS ({StopUnfinishedParts})
            SELECT count(*) FROM changed
            """, now, ct);
        var lostParts = await CountAsync($"""
            WITH r AS (
                UPDATE platform.work_items item
                SET status = 'failed', outcome_code = 'lease_lost', lease_expires_at = NULL, completed_at = @now, updated_at = @now
                WHERE item.parent_id IS NOT NULL AND item.status = 'claimed' AND item.lease_expires_at <= @now
                    AND item.attempts >= item.max_attempts AND item.cancelled_at IS NULL AND {LiveParent}
                RETURNING id)
            SELECT count(*) FROM r
            """, now, ct);
        // A cancelled claim that stopped heartbeating is over: it is neither requeued nor failed.
        await CountAsync("""
            WITH r AS (
                UPDATE platform.work_items
                SET status = 'cancelled', outcome_code = 'cancelled', lease_expires_at = NULL, completed_at = @now, updated_at = @now
                WHERE status = 'claimed' AND lease_expires_at <= @now AND cancelled_at IS NOT NULL
                RETURNING id)
            SELECT count(*) FROM r
            """, now, ct);
        // Roots closed by an older Core can leave unfinished parts in the table.
        await CountAsync($"""
            WITH r AS (
                UPDATE platform.work_items item
                SET status = 'cancelled', cancelled_at = @now, outcome_code = 'cancelled',
                    completed_at = @now, updated_at = @now, lease_expires_at = NULL, claimed_by = NULL
                WHERE item.parent_id IS NOT NULL AND item.status IN ('queued', 'claimed')
                    AND item.cancelled_at IS NULL AND NOT {LiveParent}
                RETURNING id)
            SELECT count(*) FROM r
            """, now, ct);
        return new ReapResult(expired, requeued, lostRoots + lostParts);
    }

    /// <summary>Reads one item without tracking.</summary>
    internal async Task SaveShoppingDecisionAsync(WorkItemId id, string outcome, CancellationToken ct)
    {
        await using var command = Command("UPDATE platform.work_items SET outcome = @outcome WHERE id = @id",
            Json("outcome", outcome), P("id", id.Value));
        await command.ExecuteNonQueryAsync(ct);
    }

    public Task<WorkItem?> GetAsync(WorkItemId id, CancellationToken ct) =>
        db.WorkItems.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);

    private async Task<int> CountAsync(string sql, DateTimeOffset now, CancellationToken ct)
    {
        await using var command = Command(sql, P("now", now));
        return (int)(long)(await command.ExecuteScalarAsync(ct))!;
    }

    private async Task SignalAsync(CancellationToken ct)
    {
        await using var command = Command($"SELECT {Notify}::text");
        await command.ExecuteScalarAsync(ct);
    }

    private sealed record ItemState(string Status, int Generation, string? OutcomeCode);

    private async Task<ItemState?> ReadStateAsync(WorkItemId id, CancellationToken ct)
    {
        await using var command = Command("SELECT status, lease_generation, outcome_code FROM platform.work_items WHERE id = @id", P("id", id.Value));
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct)
            ? new ItemState(reader.GetString(0), reader.GetInt32(1), reader.IsDBNull(2) ? null : reader.GetString(2))
            : null;
    }

    private Task ReadyAsync(CancellationToken ct) => db.Database.OpenConnectionAsync(ct);

    private NpgsqlCommand Command(string sql, params NpgsqlParameter[] parameters)
    {
        var connection = (NpgsqlConnection)db.Database.GetDbConnection();
        var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Transaction = (NpgsqlTransaction?)db.Database.CurrentTransaction?.GetDbTransaction();
        command.Parameters.AddRange(parameters);
        return command;
    }

    private static NpgsqlParameter P(string name, object value) => new(name, value);

    private static NpgsqlParameter Json(string name, string? value) =>
        new(name, NpgsqlDbType.Jsonb) { Value = (object?)value ?? DBNull.Value };
}
