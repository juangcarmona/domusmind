using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Knowledge.RememberedFacts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace DomusMind.Knowledge.Tests;

/// <summary>The Knowledge schema (ADR-0021, ADR-0023): tables in the module schema, history table in the schema, pgvector present.</summary>
[Collection(ServerCollection.Name)]
public sealed class KnowledgeMigrationTests(TestServer server)
{
    private static readonly string[] Tables =
        ["handoff_entries", "handoff_receipts", "handoffs", "index_embedding_profile", "memory_entries", "passages", "reconciliation_state", "remembered_facts", "remembered_home_references", "sources"];

    private const string AcceptedFactsMigration = "20261230083925_StoreAcceptedRememberedFacts";
    private const string ReferencesMigration = "20261230093815_RememberPrivateHomeReferences";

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
    public async Task Migrations_before_the_household_boundary_can_still_round_trip()
    {
        var connection = await server.CreateDatabaseAsync("knowledge_round_trip");
        await using var db = new KnowledgeDbContext(KnowledgePersistence.Options(connection));
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync(ReferencesMigration);

        await migrator.MigrateAsync("0");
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
            .MigrateAsync("20261230093815_RememberPrivateHomeReferences");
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
    public async Task Upgrading_from_accepted_facts_and_reverting_an_empty_references_table_preserves_the_facts()
    {
        var connection = await server.CreateDatabaseAsync("knowledge");
        await using var db = new KnowledgeDbContext(KnowledgePersistence.Options(connection));
        var migrations = db.Database.GetService<IMigrator>();
        await migrations.MigrateAsync(AcceptedFactsMigration);
        (await Sql.ScalarAsync<string>(connection, "SELECT to_regclass('knowledge.remembered_home_references')::text"))
            .Should().BeNull();
        var fact = new RememberedFact
        {
            Id = Guid.NewGuid(), FamilyId = Guid.NewGuid(), SpeakerAccountId = Guid.NewGuid(),
            Audience = "family", Topic = "comida", Statement = "Synthetic preference", ConfirmedAt = DateTimeOffset.UtcNow,
        };
        db.Set<RememberedFact>().Add(fact);
        await db.SaveChangesAsync();

        await migrations.MigrateAsync(ReferencesMigration);
        (await Sql.ScalarAsync<string>(connection, "SELECT to_regclass('knowledge.remembered_home_references')::text"))
            .Should().Be("knowledge.remembered_home_references");
        (await db.Set<RememberedFact>().AsNoTracking().SingleAsync()).Statement.Should().Be(fact.Statement);

        await migrations.MigrateAsync(AcceptedFactsMigration);
        (await Sql.ScalarAsync<string>(connection, "SELECT to_regclass('knowledge.remembered_home_references')::text"))
            .Should().BeNull();
        (await db.Set<RememberedFact>().AsNoTracking().SingleAsync()).Statement.Should().Be(fact.Statement);
    }

    [Fact]
    public async Task Downgrade_refuses_to_discard_a_remembered_reference()
    {
        var connection = await server.CreateDatabaseAsync("knowledge_references_downgrade");
        await using var db = new KnowledgeDbContext(KnowledgePersistence.Options(connection));
        await db.GetService<IMigrator>().MigrateAsync(ReferencesMigration);
        var id = Guid.NewGuid();
        db.Set<RememberedHomeReference>().Add(new()
        {
            Id = id, FamilyId = Guid.NewGuid(), AccountId = Guid.NewGuid(), Kind = "boiler",
            ConnectionId = Guid.NewGuid(), EntityId = "sensor.fixture_boiler", ConfirmedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        Func<Task> downgrade = () => db.Database.GetService<IMigrator>().MigrateAsync(AcceptedFactsMigration);
        await downgrade.Should().ThrowAsync<PostgresException>().WithMessage("*remembered home references exist*");
        (await db.Set<RememberedHomeReference>().AsNoTracking().SingleAsync()).Id.Should().Be(id);
    }

    [Fact]
    public async Task A_fact_that_requires_consent_cannot_be_stored_without_its_approval()
    {
        var (_, db) = await MigratedAsync();
        await using var _ = db;
        db.Set<RememberedFact>().Add(new()
        {
            Id = Guid.NewGuid(), FamilyId = Guid.NewGuid(), SpeakerAccountId = Guid.NewGuid(),
            SubjectMemberId = Guid.NewGuid(), Audience = "family", Topic = "comida",
            Statement = "Synthetic precaution", ConfirmedAt = DateTimeOffset.UtcNow, RequiresConsent = true,
        });

        Func<Task> store = () => db.SaveChangesAsync();
        var error = await store.Should().ThrowAsync<DbUpdateException>();
        error.Which.InnerException.Should().BeOfType<PostgresException>().Which.ConstraintName
            .Should().Be("ck_remembered_fact_consent");
        (await db.Set<RememberedFact>().AsNoTracking().ToListAsync()).Should().BeEmpty();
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
