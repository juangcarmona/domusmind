using DomusMind.Modules.Knowledge;
using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Domain;
using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Knowledge.Removal;
using DomusMind.Modules.Removals;
using DomusMind.Modules.Removals.Contracts;
using DomusMind.Modules.Removals.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace DomusMind.Knowledge.Tests;

internal sealed record LogLine(LogLevel Level, string Message);

internal sealed class CapturedLogs : ILoggerProvider
{
    public List<LogLine> Lines { get; } = [];

    public ILogger CreateLogger(string categoryName) => new Capture(this);

    public void Dispose()
    {
    }

    private sealed class Capture(CapturedLogs owner) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            lock (owner.Lines) owner.Lines.Add(new LogLine(logLevel, formatter(state, exception)));
        }
    }
}

/// <summary>Wraps the real ledger so a test can make it unreadable, as when its database is down.</summary>
internal sealed class SwitchableLedger(IRemovalLedger inner, LedgerSwitch ledgerSwitch) : IRemovalLedger
{
    public Task<RemovalRecord> RecordAsync(NewRemoval removal, CancellationToken cancellationToken) => inner.RecordAsync(removal, cancellationToken);

    public Task<IReadOnlyList<RemovalRecord>> ReadSinceAsync(long afterSequence, CancellationToken cancellationToken) =>
        ledgerSwitch.Down ? throw new NpgsqlException("the ledger database is down") : inner.ReadSinceAsync(afterSequence, cancellationToken);

    public Task<IReadOnlyList<RemovalRecord>> ReadAllAsync(CancellationToken cancellationToken) =>
        ledgerSwitch.Down ? throw new NpgsqlException("the ledger database is down") : inner.ReadAllAsync(cancellationToken);
}

internal sealed class LedgerSwitch
{
    public bool Down { get; set; }
}

/// <summary>
/// The Knowledge and Removals modules composed as the Api composes them, over two throwaway databases. <see cref="RestartAsync"/>
/// builds a new provider on the same databases: a new process, with no in-memory state.
/// </summary>
internal sealed class RemovalWorld : IAsyncDisposable
{
    public const string Documents = "documents";

    private RemovalWorld(string knowledge, string ledger, ServiceProvider provider, LedgerSwitch ledgerSwitch, CapturedLogs logs, FakeEmbeddingGenerator embeddings)
    {
        KnowledgeConnection = knowledge;
        LedgerConnection = ledger;
        Provider = provider;
        Switch = ledgerSwitch;
        Logs = logs;
        Embeddings = embeddings;
    }

    public string KnowledgeConnection { get; }
    public string LedgerConnection { get; }
    public ServiceProvider Provider { get; private set; }
    public LedgerSwitch Switch { get; }
    public CapturedLogs Logs { get; private set; }
    public FakeEmbeddingGenerator Embeddings { get; }

    public static async Task<RemovalWorld> CreateAsync(TestServer server)
    {
        var knowledge = await server.CreateDatabaseAsync("knowledge");
        var ledger = await server.CreateDatabaseAsync("removals");
        var ledgerSwitch = new LedgerSwitch();
        var embeddings = new FakeEmbeddingGenerator();
        var logs = new CapturedLogs();
        var provider = Build(knowledge, ledger, ledgerSwitch, embeddings, logs);
        await RemovalsModule.MigrateRemovalsAsync(provider, CancellationToken.None);
        await KnowledgeModule.MigrateKnowledgeAsync(provider, CancellationToken.None);
        return new RemovalWorld(knowledge, ledger, provider, ledgerSwitch, logs, embeddings);
    }

    private static ServiceProvider Build(string knowledge, string ledger, LedgerSwitch ledgerSwitch, FakeEmbeddingGenerator embeddings, CapturedLogs logs, string embeddingRevision = "")
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:domusmind"] = knowledge,
            ["ConnectionStrings:removals"] = ledger,
            ["Knowledge:EmbeddingRevision"] = embeddingRevision,
        }).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Trace).AddProvider(logs));
        services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(embeddings);
        services.AddRemovalsModule(configuration);
        services.AddKnowledgeModule(configuration);
        services.AddSingleton(ledgerSwitch);
        services.AddScoped<RemovalLedger>();
        services.AddScoped<IRemovalLedger>(sp => new SwitchableLedger(sp.GetRequiredService<RemovalLedger>(), sp.GetRequiredService<LedgerSwitch>()));
        return services.BuildServiceProvider();
    }

    /// <summary>A new process on the same databases.</summary>
    public async Task RestartAsync(string embeddingRevision = "")
    {
        await Provider.DisposeAsync();
        Logs = new CapturedLogs();
        Provider = Build(KnowledgeConnection, LedgerConnection, Switch, Embeddings, Logs, embeddingRevision);
    }

    /// <summary>Runs the hosted service the way the host does at start.</summary>
    public async Task StartGuardAsync()
    {
        var guard = Provider.GetServices<IHostedService>().OfType<RemovalGuard>().Single();
        await guard.StartAsync(CancellationToken.None);
    }

    public async Task<RemovalRecord> RemoveAsync(string sourceId, string reason = RemovalReasons.Withdrawn, bool retired = false, string module = Documents, string? memberId = null)
    {
        using var scope = Provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IRemovalLedger>().RecordAsync(new NewRemoval(module, sourceId, reason, retired, memberId), CancellationToken.None);
    }

    /// <summary>Indexes one passage of a source through the real indexer.</summary>
    public async Task IndexAsync(string sourceId, string version = "v1", string text = "The boiler service contract renews every March.")
    {
        using var scope = Provider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DomusMind.Modules.Knowledge.Indexing.PassageIndexer>()
            .IndexAsync(Documents, sourceId, version, [new DomusMind.Modules.Knowledge.Indexing.PassageDraft("page 1", text)], CancellationToken.None);
    }

    public async Task RecordMemoryFromAsync(string sourceId, string body = "Boiler contract summary.")
    {
        using var scope = Provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<KnowledgeDbContext>();
        db.MemoryEntries.Add(new MemoryEntry
        {
            Id = MemoryEntryId.New(), HouseholdId = MemoryWorld.Household, Type = MemoryTypes.SessionContext, Owner = MemoryWorld.AliceActor, Audience = MemoryActors.Household,
            SourceModule = Documents, SourceRecordId = sourceId, SourceVersion = "v1", State = MemoryEntryStates.Accepted,
            Version = 1, CreatedAt = DateTimeOffset.UtcNow, ExpiresAt = DateTimeOffset.UtcNow.AddDays(30), Body = body,
        });
        await db.SaveChangesAsync();
    }

    public Task<long> CountAsync(string table, string where = "true") => Sql.ScalarAsync<long>(KnowledgeConnection, $"SELECT count(*) FROM knowledge.{table} WHERE {where}");

    public Task<string?> StateOfAsync(string sourceId) =>
        Sql.ScalarAsync<string>(KnowledgeConnection, $"SELECT state FROM knowledge.sources WHERE source_id = '{sourceId}'");

    public async Task<bool> IsOpenAsync()
    {
        using var scope = Provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IKnowledgeReadGate>().IsOpenAsync(CancellationToken.None);
    }

    /// <summary>Copies the knowledge tables into schema "backup", as a backup taken now.</summary>
    public Task BackUpAsync() => ExecuteAsync("""
        DROP SCHEMA IF EXISTS backup CASCADE;
        CREATE SCHEMA backup;
        CREATE TABLE backup.sources AS TABLE knowledge.sources;
        CREATE TABLE backup.passages AS SELECT id, source_ref, version, ordinal, place, text, embedding FROM knowledge.passages;
        CREATE TABLE backup.memory_entries AS TABLE knowledge.memory_entries;
        CREATE TABLE backup.reconciliation_state AS TABLE knowledge.reconciliation_state;
        CREATE TABLE backup.index_embedding_profile AS TABLE knowledge.index_embedding_profile;
        """);

    /// <summary>Replaces the knowledge tables with the backup: an older database restored over the current one.</summary>
    public Task RestoreAsync() => ExecuteAsync("""
        DELETE FROM knowledge.passages;
        DELETE FROM knowledge.sources;
        DELETE FROM knowledge.memory_entries;
        DELETE FROM knowledge.reconciliation_state;
        INSERT INTO knowledge.sources SELECT * FROM backup.sources;
        INSERT INTO knowledge.passages (id, source_ref, version, ordinal, place, text, embedding)
            SELECT id, source_ref, version, ordinal, place, text, embedding FROM backup.passages;
        INSERT INTO knowledge.memory_entries SELECT * FROM backup.memory_entries;
        INSERT INTO knowledge.reconciliation_state SELECT * FROM backup.reconciliation_state;
        UPDATE knowledge.index_embedding_profile SET profile = (SELECT profile FROM backup.index_embedding_profile);
        """);

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(KnowledgeConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public async ValueTask DisposeAsync() => await Provider.DisposeAsync();
}
