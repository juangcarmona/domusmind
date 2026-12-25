namespace DomusMind.Modules.Platform.Queue;

/// <summary>Model call accounting and the routing read for the model endpoint (ADR-0022 decision 5, ADR-0028). Every statement resolves the part to its root.</summary>
internal sealed partial class WorkQueue
{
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
    public async Task<bool> TryChargeCallAsync(Guid itemId, CancellationToken ct)
    {
        await ReadyAsync(ct);
        await using var command = Command("""
            UPDATE platform.work_budgets SET model_calls_used = model_calls_used + 1
            WHERE root_id = (SELECT root_id FROM platform.work_items WHERE id = @id)
              AND model_calls_used + 1 <= model_calls_limit AND tokens_used < tokens_limit
            """, P("id", itemId));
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

    /// <summary>Marks the part and its root. Marks only tighten and are never cleared.</summary>
    public async Task MarkDocumentDerivedAsync(Guid itemId, CancellationToken ct)
    {
        await ReadyAsync(ct);
        await using var command = Command("""
            UPDATE platform.work_items SET document_derived = true
            WHERE id = @id OR id = (SELECT root_id FROM platform.work_items WHERE id = @id)
            """, P("id", itemId));
        await command.ExecuteNonQueryAsync(ct);
    }
}
