using DomusMind.Modules.Knowledge.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace DomusMind.Knowledge.Tests;

/// <summary>The Knowledge schema (ADR-0021, ADR-0023): tables in the module schema, history table in the schema, pgvector present.</summary>
[Collection(ServerCollection.Name)]
public sealed class KnowledgeMigrationTests(TestServer server)
{
    private static readonly string[] Tables =
        ["handoff_entries", "handoff_receipts", "handoffs", "index_embedding_profile", "memory_entries", "passages", "reconciliation_state", "sources"];

    private async Task<(string Connection, KnowledgeDbContext Db)> MigratedAsync()
    {
        var connection = await server.CreateDatabaseAsync("knowledge");
        var db = new KnowledgeDbContext(KnowledgePersistence.Options(connection));
        await db.Database.MigrateAsync();
        return (connection, db);
    }

    [Fact]
    public async Task Migration_creates_every_table_in_the_knowledge_schema_and_nowhere_else()
    {
        var (connection, db) = await MigratedAsync();
        await using var _ = db;

        var inSchema = await Sql.ColumnAsync(connection,
            "SELECT table_name FROM information_schema.tables WHERE table_schema = 'knowledge' AND table_name <> '__EFMigrationsHistory' ORDER BY table_name");
        inSchema.Should().Equal(Tables);

        var outside = await Sql.ColumnAsync(connection,
            "SELECT table_schema || '.' || table_name FROM information_schema.tables WHERE table_schema NOT IN ('knowledge','pg_catalog','information_schema')");
        outside.Should().BeEmpty("the module owns its schema only (ADR-0023)");
    }

    [Fact]
    public async Task The_migrations_history_table_sits_in_the_module_schema()
    {
        var (connection, db) = await MigratedAsync();
        await using var _ = db;

        (await Sql.ScalarAsync<string>(connection, "SELECT to_regclass('knowledge.\"__EFMigrationsHistory\"')::text")).Should().NotBeNull();
        (await Sql.ScalarAsync<string>(connection, "SELECT to_regclass('public.\"__EFMigrationsHistory\"')::text")).Should().BeNull();
    }

    [Fact]
    public async Task The_vector_extension_exists_and_the_embedding_column_is_a_vector()
    {
        var (connection, db) = await MigratedAsync();
        await using var _ = db;

        (await Sql.ScalarAsync<long>(connection, "SELECT count(*) FROM pg_extension WHERE extname = 'vector'")).Should().Be(1);
        (await Sql.ScalarAsync<string>(connection,
            "SELECT udt_name FROM information_schema.columns WHERE table_schema='knowledge' AND table_name='passages' AND column_name='embedding'"))
            .Should().Be("vector");
    }

    [Fact]
    public async Task The_full_text_column_is_generated_and_there_is_no_vector_index()
    {
        var (connection, db) = await MigratedAsync();
        await using var _ = db;

        (await Sql.ScalarAsync<string>(connection,
            "SELECT is_generated FROM information_schema.columns WHERE table_schema='knowledge' AND table_name='passages' AND column_name='tsv'"))
            .Should().Be("ALWAYS");
        var indexes = await Sql.ColumnAsync(connection, "SELECT indexdef FROM pg_indexes WHERE schemaname='knowledge' AND tablename='passages'");
        indexes.Should().NotContain(i => i.Contains("hnsw", StringComparison.OrdinalIgnoreCase) || i.Contains("ivfflat", StringComparison.OrdinalIgnoreCase),
            "exact search only: an approximate index filters after it searches (ADR-0021 decision 4)");
        indexes.Should().Contain(i => i.Contains("USING gin", StringComparison.OrdinalIgnoreCase) && i.Contains("tsv"));
        indexes.Should().Contain(i => i.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase) && i.Contains("ordinal"));
    }

    [Fact]
    public async Task The_model_has_no_pending_changes()
    {
        var (_, db) = await MigratedAsync();
        await using var _ = db;

        db.Database.HasPendingModelChanges().Should().BeFalse();
    }

    [Fact]
    public async Task Migrating_down_removes_the_tables_and_up_again_restores_them()
    {
        var (connection, db) = await MigratedAsync();
        await using var _ = db;

        await db.Database.GetService<Microsoft.EntityFrameworkCore.Migrations.IMigrator>().MigrateAsync("0");
        (await Sql.ColumnAsync(connection, "SELECT table_name FROM information_schema.tables WHERE table_schema = 'knowledge' AND table_name <> '__EFMigrationsHistory'"))
            .Should().BeEmpty();

        await db.Database.MigrateAsync();
        (await Sql.ColumnAsync(connection, "SELECT table_name FROM information_schema.tables WHERE table_schema = 'knowledge' AND table_name <> '__EFMigrationsHistory' ORDER BY table_name"))
            .Should().Equal(Tables);
    }

    [Fact]
    public async Task Page_coverage_migration_keeps_legacy_sources_and_passages_without_guessing_coverage()
    {
        var connection = await server.CreateDatabaseAsync("knowledge_legacy_coverage");
        await using var db = new KnowledgeDbContext(KnowledgePersistence.Options(connection));
        await db.GetService<Microsoft.EntityFrameworkCore.Migrations.IMigrator>()
            .MigrateAsync("20261227003000_AddIndexEmbeddingProfile");
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO knowledge.sources (id, owning_module, source_id, current_version, state, updated_at)
            VALUES ('d85343f5-b66b-4555-b3e5-79482d63eee4', 'documents', 'fixture', 'v1', 'published', now());
            INSERT INTO knowledge.passages (id, source_ref, version, ordinal, place, text, embedding)
            VALUES (gen_random_uuid(), 'd85343f5-b66b-4555-b3e5-79482d63eee4', 'v1', 0, 'page 1', 'Synthetic text', array_fill(1::real, ARRAY[768])::vector);
            """);
        var oldGeneration = await db.Reconciliation.Select(row => row.IndexGeneration).SingleAsync();

        await db.Database.MigrateAsync();

        (await db.Sources.AsNoTracking().SingleAsync()).MissingPages.Should().BeNull();
        (await db.Passages.AsNoTracking().SingleAsync()).Text.Should().Be("Synthetic text");
        (await db.Reconciliation.Select(row => row.IndexGeneration).SingleAsync()).Should().NotBe(oldGeneration);
    }

    [Fact]
    public async Task The_reconciliation_state_starts_unreconciled_with_a_single_row_rule()
    {
        var (connection, db) = await MigratedAsync();
        await using var _ = db;

        (await Sql.ScalarAsync<long>(connection, "SELECT count(*) FROM knowledge.reconciliation_state")).Should().Be(1);
        (await Sql.ScalarAsync<long>(connection, "SELECT last_applied_sequence FROM knowledge.reconciliation_state")).Should().Be(0);
        (await Sql.ScalarAsync<string>(connection, "SELECT status FROM knowledge.reconciliation_state")).Should().Be("pending");
    }
}
