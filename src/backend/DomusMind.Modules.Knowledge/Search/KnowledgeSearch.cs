using System.Text.RegularExpressions;
using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Indexing;
using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Knowledge.Removal;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using NpgsqlTypes;
using Pgvector;

namespace DomusMind.Modules.Knowledge.Search;

/// <summary>
/// Scoped search (ADR-0021 decision 4). The permitted (source, version) pairs are joined first, so every later step sees only
/// those rows. Inside that set the ranks come from the exact cosine distance (no index) and from <c>ts_rank_cd</c>, which uses
/// nothing computed over the whole collection; the two ranks are fused by reciprocal rank. If the embedding model cannot
/// answer, the result says so and holds no passages.
/// </summary>
internal sealed partial class KnowledgeSearch(KnowledgeDbContext db, PassageEmbedder embedder, IKnowledgeReadGate gate)
{
    public const int MaxLimit = 50;
    private const int PoolSize = 100;
    private const int RankConstant = 60;

    public async Task<SearchResult> SearchAsync(PermittedScope scope, string query, int limit, CancellationToken cancellationToken, bool textOnly = false)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (!await gate.IsOpenAsync(cancellationToken)) return SearchResult.Closed;
        if (scope.IsEmpty || string.IsNullOrWhiteSpace(query)) return SearchResult.Empty;

        var boundedLimit = Math.Clamp(limit, 1, MaxLimit);
        if (textOnly)
            return new SearchResult(true, await RankAsync(scope, query, null, boundedLimit, cancellationToken));

        if (!await IndexProfileFence.IsCompatibleAsync(db, embedder.Profile, cancellationToken))
            return SearchResult.Unavailable;
        var vectors = await embedder.EmbedAsync([query], cancellationToken);
        if (vectors is not [var vector]) return SearchResult.Unavailable;

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var profile = await IndexProfileFence.LockAsync(db, exclusive: false, cancellationToken);
        if (!await IndexProfileFence.CanUseAsync(db, profile.Profile, embedder.Profile, cancellationToken))
            return SearchResult.Unavailable;

        var passages = await RankAsync(scope, query, vector, boundedLimit, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new SearchResult(true, passages);
    }

    private async Task<List<SearchPassage>> RankAsync(PermittedScope scope, string query, float[]? queryVector, int limit, CancellationToken ct)
    {
        await db.Database.OpenConnectionAsync(ct);
        var connection = (NpgsqlConnection)db.Database.GetDbConnection();
        await using var command = connection.CreateCommand();
        command.Transaction = (NpgsqlTransaction?)db.Database.CurrentTransaction?.GetDbTransaction();
        command.CommandText = Sql;
        command.Parameters.AddWithValue("modules", NpgsqlDbType.Array | NpgsqlDbType.Text, scope.Versions.Select(v => v.OwningModule).ToArray());
        command.Parameters.AddWithValue("sources", NpgsqlDbType.Array | NpgsqlDbType.Text, scope.Versions.Select(v => v.SourceId).ToArray());
        command.Parameters.AddWithValue("versions", NpgsqlDbType.Array | NpgsqlDbType.Text, scope.Versions.Select(v => v.Version).ToArray());
        command.Parameters.Add(new NpgsqlParameter { ParameterName = "embedding", DataTypeName = "vector",
            Value = queryVector is null ? DBNull.Value : new Vector(queryVector) });
        command.Parameters.AddWithValue("textOnly", NpgsqlDbType.Boolean, queryVector is null);
        command.Parameters.AddWithValue("words", NpgsqlDbType.Text, WordQuery(query));
        command.Parameters.AddWithValue("pool", NpgsqlDbType.Integer, PoolSize);
        command.Parameters.AddWithValue("k", NpgsqlDbType.Integer, RankConstant);
        command.Parameters.AddWithValue("limit", NpgsqlDbType.Integer, limit);

        var found = new List<SearchPassage>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            found.Add(new SearchPassage(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.GetDouble(5)));
        return found;
    }

    /// <summary>The query words joined with OR, so a natural-language question still matches a passage that holds some of its words.</summary>
    internal static string WordQuery(string query) =>
        string.Join(" | ", Words().Matches(query).Select(m => m.Value.ToLowerInvariant()).Distinct().Take(32));

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex Words();

    private const string Sql = """
        WITH permitted AS (
            SELECT s.id AS source_id, p.version
            FROM unnest(@modules::text[], @sources::text[], @versions::text[]) AS p(module, source, version)
            JOIN knowledge.sources s
              ON s.owning_module = p.module AND s.source_id = p.source
             AND s.current_version = p.version AND s.state = 'published'),
        scoped AS (
            SELECT ps.id, ps.embedding, ps.tsv
            FROM knowledge.passages ps
            JOIN permitted pm ON pm.source_id = ps.source_ref AND pm.version = ps.version
            WHERE @textOnly OR vector_dims(ps.embedding) = vector_dims(@embedding)),
        by_meaning AS (
            SELECT id, row_number() OVER (ORDER BY embedding <=> @embedding, id) AS rank
            FROM (SELECT id, embedding FROM scoped WHERE NOT @textOnly ORDER BY embedding <=> @embedding, id LIMIT @pool) top),
        by_words AS (
            SELECT id, row_number() OVER (ORDER BY ranked DESC, id) AS rank
            FROM (SELECT sc.id, ts_rank_cd(sc.tsv, to_tsquery('simple', @words)) AS ranked
                  FROM scoped sc
                  WHERE @words <> '' AND sc.tsv @@ to_tsquery('simple', @words)
                  ORDER BY ranked DESC, sc.id LIMIT @pool) top),
        fused AS (
            SELECT coalesce(m.id, w.id) AS id,
                   coalesce(1.0 / (@k + m.rank), 0) + coalesce(1.0 / (@k + w.rank), 0) AS score
            FROM by_meaning m FULL OUTER JOIN by_words w ON w.id = m.id)
        SELECT src.owning_module, src.source_id, ps.version, ps.place, ps.text, f.score::double precision
        FROM fused f
        JOIN knowledge.passages ps ON ps.id = f.id
        JOIN knowledge.sources src ON src.id = ps.source_ref
        ORDER BY f.score DESC, ps.id
        LIMIT @limit
        """;
}
