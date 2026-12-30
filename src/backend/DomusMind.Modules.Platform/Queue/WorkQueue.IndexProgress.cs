using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Modules.Platform.Queue;

internal sealed partial class WorkQueue
{
    internal async Task<Dictionary<string, KnowledgeIndexProgress>> ReadIndexProgressAsync(string[] keys, CancellationToken ct)
    {
        await ReadyAsync(ct);
        await using var command = Command("""
            SELECT idempotency_key, status, outcome_code
            FROM platform.work_items
            WHERE kind = @kind AND idempotency_key = ANY(@keys)
            """, P("kind", KnowledgeIndexWork.Kind), P("keys", keys));
        await using var reader = await command.ExecuteReaderAsync(ct);
        var progress = new Dictionary<string, KnowledgeIndexProgress>(StringComparer.Ordinal);
        while (await reader.ReadAsync(ct))
            progress.Add(reader.GetString(0), new KnowledgeIndexProgress(reader.GetString(1), reader.IsDBNull(2) ? null : reader.GetString(2)));
        return progress;
    }
}
