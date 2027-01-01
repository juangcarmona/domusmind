using DomusMind.Api.Tests.Languages;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DomusMind.Api.Tests.Operation;

/// <summary>
/// ADR-0023: migration up, down and model parity on a fresh PostgreSQL database per test (Testcontainers by default,
/// or the server named by DOMUSMIND_TEST_POSTGRES). All rows are synthetic.
/// </summary>
public sealed partial class OperationMigrationPostgreSqlTests
{
    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly string admin;
        private readonly string name = $"operation_test_{Guid.NewGuid():N}";

        private TestDatabase(string admin) => this.admin = admin;

        public string ConnectionString => new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString;

        public static async Task<TestDatabase> CreateAsync()
        {
            var db = new TestDatabase(await PostgreSqlServer.AdminConnectionStringAsync());
            await ExecuteAsync(db.admin, $"CREATE DATABASE \"{db.name}\"");
            return db;
        }

        public OperationDbContext Context() => new(OperationPersistence.Options(ConnectionString));

        public async Task<long> CountAsync(string sql)
        {
            await using var connection = new NpgsqlConnection(ConnectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            return Convert.ToInt64(await command.ExecuteScalarAsync());
        }

        private static async Task ExecuteAsync(string connectionString, string sql)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync();
        }

        public async ValueTask DisposeAsync()
        {
            PostgreSqlServer.ClearPool(ConnectionString);
            await ExecuteAsync(admin, $"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)");
        }
    }

    private const string TablesInSchema =
        "SELECT count(*) FROM information_schema.tables WHERE table_schema = 'operation' AND table_name <> '__EFMigrationsHistory'";

    [Fact]
    public async Task Up_creates_the_operation_tables_and_the_history_table_in_the_operation_schema()
    {
        await using var database = await TestDatabase.CreateAsync();

        await using (var db = database.Context()) await db.Database.MigrateAsync();

        (await database.CountAsync(TablesInSchema)).Should().Be(18);
        (await database.CountAsync("SELECT count(*) FROM information_schema.tables WHERE table_schema = 'operation' AND table_name = 'home_classification_proposals'")).Should().Be(1);
        (await database.CountAsync("SELECT count(*) FROM information_schema.tables WHERE table_schema = 'operation' AND table_name = '__EFMigrationsHistory'")).Should().Be(1);
        (await database.CountAsync("SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public'")).Should().Be(0);
    }

    [Fact]
    public async Task Separate_home_connections_keep_review_and_revocation_after_postgresql_reload()
    {
        await using var database = await TestDatabase.CreateAsync();
        var firstId = Guid.NewGuid();
        var secondId = Guid.NewGuid();
        await using (var db = database.Context())
        {
            await db.Database.MigrateAsync();
            foreach (var id in new[] { firstId, secondId })
            {
                var connection = HomeAssistantConnection.Create(id, Guid.NewGuid(), "Example home");
                connection.SetConfigured(true);
                connection.SetEnabled(true);
                connection.ObserveOperation("read-state", "v1", true);
                connection.ReviewOperation("read-state", "v1");
                db.HomeAssistantConnections.Add(connection);
            }
            await db.SaveChangesAsync();
        }
        await using (var db = database.Context())
        {
            var first = await db.HomeAssistantConnections.Include(x => x.Operations).SingleAsync(x => x.Id == firstId);
            first.RevokeOperation("read-state");
            await db.SaveChangesAsync();
        }
        await using (var db = database.Context())
        {
            var connections = await db.HomeAssistantConnections.Include(x => x.Operations).ToListAsync();
            connections.Single(x => x.Id == firstId).CanUse("read-state").Should().BeFalse();
            connections.Single(x => x.Id == secondId).CanUse("read-state").Should().BeTrue();
        }
    }

    [Fact]
    public async Task Down_removes_every_table_and_leaves_the_database_otherwise_untouched()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using var db = database.Context();
        await db.Database.MigrateAsync();

        await db.GetService<IMigrator>().MigrateAsync("0");

        (await database.CountAsync(TablesInSchema)).Should().Be(0);
        (await database.CountAsync("SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public'")).Should().Be(0);
    }

    [Fact]
    public async Task The_context_has_no_pending_model_changes()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using var db = database.Context();

        db.Database.HasPendingModelChanges().Should().BeFalse("the migration snapshot must match the model");
    }

    [Fact]
    public async Task The_database_enforces_unique_node_names_fingerprints_tokens_and_idempotency_keys()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using (var db = database.Context())
        {
            await db.Database.MigrateAsync();
            await CapabilitySeeder.SeedAsync(db, CancellationToken.None);
            var now = DateTimeOffset.UtcNow;
            var first = new OperationNode { Id = Guid.NewGuid(), Name = "node-a", State = NodeState.Enabled, CertificateFingerprint = "AA", CreatedAt = now };
            db.Nodes.Add(first);
            await db.SaveChangesAsync();

            await using var duplicateName = database.Context();
            duplicateName.Nodes.Add(new OperationNode { Id = Guid.NewGuid(), Name = "node-a", State = NodeState.Configured, CreatedAt = now });
            await duplicateName.Invoking(c => c.SaveChangesAsync()).Should().ThrowAsync<DbUpdateException>();

            await using var duplicateFingerprint = database.Context();
            duplicateFingerprint.Nodes.Add(new OperationNode { Id = Guid.NewGuid(), Name = "node-b", State = NodeState.Enabled, CertificateFingerprint = "AA", CreatedAt = now });
            await duplicateFingerprint.Invoking(c => c.SaveChangesAsync()).Should().ThrowAsync<DbUpdateException>();

            NodeWorkRequest Request() => new()
            {
                Id = Guid.NewGuid(), NodeId = first.Id, CapabilityId = "uptime", ParametersJson = "{}", RequestedBy = "operator-agent",
                IdempotencyKey = "same-key", State = RequestState.Queued, CreatedAt = now
            };
            db.Requests.Add(Request());
            await db.SaveChangesAsync();
            await using var duplicateKey = database.Context();
            duplicateKey.Requests.Add(Request());
            await duplicateKey.Invoking(c => c.SaveChangesAsync()).Should().ThrowAsync<DbUpdateException>();

            db.EnrolmentTokens.Add(new EnrolmentToken { Id = Guid.NewGuid(), NodeId = first.Id, TokenHash = "h", ExpiresAt = now.AddHours(1) });
            await db.SaveChangesAsync();
            await using var duplicateToken = database.Context();
            duplicateToken.EnrolmentTokens.Add(new EnrolmentToken { Id = Guid.NewGuid(), NodeId = first.Id, TokenHash = "h", ExpiresAt = now.AddHours(1) });
            await duplicateToken.Invoking(c => c.SaveChangesAsync()).Should().ThrowAsync<DbUpdateException>();
        }
    }

    [Fact]
    public async Task The_module_entry_point_migrates_and_seeds_the_catalogue_and_is_idempotent()
    {
        await using var database = await TestDatabase.CreateAsync();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:domusmind"] = database.ConnectionString })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOperationPersistence(configuration);
        await using var provider = services.BuildServiceProvider();

        await OperationModule.MigrateOperationAsync(provider, CancellationToken.None);
        await OperationModule.MigrateOperationAsync(provider, CancellationToken.None);

        (await database.CountAsync("SELECT count(*) FROM operation.capabilities")).Should().Be(12);
    }
}
