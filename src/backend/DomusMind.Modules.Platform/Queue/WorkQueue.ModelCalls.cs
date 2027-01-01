using System.Text.Json;
using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Modules.Platform.Queue;

/// <summary>Model call accounting and the routing read for the model endpoint (ADR-0022 decision 5, ADR-0028). Every statement resolves the part to its root.</summary>
internal sealed partial class WorkQueue
{
    // Delegation, terminal transitions and model accounting take the root lock before touching its parts or budget.
    private const string LockLiveClaimRoot = """
        SELECT root.id FROM platform.work_items item JOIN platform.work_items root ON root.id = item.root_id
        WHERE item.id = @id AND item.lease_generation = @generation
            AND item.status = 'claimed' AND item.cancelled_at IS NULL AND item.lease_expires_at > @now
            AND root.status IN ('queued', 'claimed') AND root.cancelled_at IS NULL AND root.deadline_at > @now
        FOR UPDATE OF root
        """;

    /// <summary>
    /// The routing that applies to a live claim. Local only wins: the root's routing, the root's document mark and the part's
    /// own routing are all consulted, so a part cannot loosen what the root decided.
    /// </summary>
    public async Task<string?> EffectiveRoutingAsync(Guid itemId, CancellationToken ct)
    {
        await ReadyAsync(ct);
        await using var command = Command("""
            SELECT CASE WHEN r.routing = 'local_only' OR r.document_derived OR i.routing = 'local_only' OR i.document_derived
                        THEN 'local_only' ELSE 'hosted_allowed' END
            FROM platform.work_items i JOIN platform.work_items r ON r.id = i.root_id
            WHERE i.id = @id
            """, P("id", itemId));
        return await command.ExecuteScalarAsync(ct) as string;
    }

    /// <summary>Charges one call in one conditional UPDATE: admitted only while calls and tokens remain, so concurrent parts cannot overspend.</summary>
    public async Task<bool> TryChargeCallAsync(Guid itemId, int generation, CancellationToken ct)
    {
        await ReadyAsync(ct);
        await using var command = Command($"""
            WITH live_root AS ({LockLiveClaimRoot})
            UPDATE platform.work_budgets SET model_calls_used = model_calls_used + 1
            WHERE root_id = (SELECT id FROM live_root)
                AND model_calls_used + 1 <= model_calls_limit AND tokens_used < tokens_limit
            """, P("id", itemId), P("generation", generation), P("now", clock.GetUtcNow()));
        return await command.ExecuteNonQueryAsync(ct) == 1;
    }

    /// <summary>Adds used tokens, clamped to the limit so the check constraint holds. The next call is refused once the limit is reached.</summary>
    public async Task AddTokensAsync(Guid itemId, int tokens, CancellationToken ct)
    {
        if (tokens < 1) return;
        await ReadyAsync(ct);
        await using var command = Command("""
            UPDATE platform.work_budgets SET tokens_used = LEAST(tokens_limit, tokens_used + @n)
            WHERE root_id = (SELECT root_id FROM platform.work_items WHERE id = @id)
            """, P("n", tokens), P("id", itemId));
        await command.ExecuteNonQueryAsync(ct);
    }

    // A delegated read belongs to the whole request. Keep the union under the same live root lock.
    internal async Task<bool> TrackListsAsync(Guid itemId, int generation, Guid[] ids, CancellationToken ct)
    {
        if (ids.Length == 0) return true;
        await ReadyAsync(ct);
        await using var command = Command($"""
            WITH live_root AS ({LockLiveClaimRoot})
            UPDATE platform.work_items root
            SET list_evidence = ARRAY(SELECT DISTINCT unnest(root.list_evidence || @ids))
            FROM live_root WHERE root.id = live_root.id AND root.list_evidence IS NOT NULL
            """, P("id", itemId), P("generation", generation), P("now", clock.GetUtcNow()), P("ids", ids));
        return await command.ExecuteNonQueryAsync(ct) == 1;
    }

    /// <summary>Marks the part and its root. Marks only tighten and are never cleared.</summary>
    public async Task<bool> MarkDocumentDerivedAsync(Guid itemId, int generation, CancellationToken ct,
        IReadOnlyCollection<AgentDocumentVersion>? evidence = null)
    {
        await ReadyAsync(ct);
        await using var command = Command($"""
            WITH live_root AS ({LockLiveClaimRoot})
            UPDATE platform.work_items item
            SET document_derived = true,
                document_evidence = (
                    SELECT coalesce(jsonb_agg(DISTINCT value), '[]'::jsonb)
                    FROM jsonb_array_elements(item.document_evidence || @evidence))
            FROM live_root WHERE item.id = @id OR item.id = live_root.id
            """, P("id", itemId), P("generation", generation), P("now", clock.GetUtcNow()),
            Json("evidence", JsonSerializer.Serialize(evidence ?? [])));
        return await command.ExecuteNonQueryAsync(ct) > 0;
    }
}
