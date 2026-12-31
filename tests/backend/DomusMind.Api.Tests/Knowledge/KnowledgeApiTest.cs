using DomusMind.Api.Tests.Platform;
using Npgsql;

namespace DomusMind.Api.Tests.Knowledge;

/// <summary>Each test owns a fresh core and ledger pair. A fresh ledger with a reused core is a rollback.</summary>
public abstract class KnowledgeApiTest : IAsyncLifetime
{
    private readonly string ledgerName = $"ledger_api_tests_{Guid.NewGuid():N}";

    protected AgentApiDatabase Database { get; } = new();
    protected string LedgerConnection => new NpgsqlConnectionStringBuilder(Database.ConnectionString)
    {
        Database = ledgerName,
        Pooling = false,
    }.ConnectionString;

    public async Task InitializeAsync()
    {
        await Database.InitializeAsync();
        await using var core = new NpgsqlConnection(Database.ConnectionString);
        await core.OpenAsync();
        await using var create = new NpgsqlCommand($"CREATE DATABASE \"{ledgerName}\"", core);
        await create.ExecuteNonQueryAsync();
    }

    public async Task DisposeAsync()
    {
        try
        {
            await using var core = new NpgsqlConnection(Database.ConnectionString);
            await core.OpenAsync();
            await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{ledgerName}\" WITH (FORCE)", core);
            await drop.ExecuteNonQueryAsync();
        }
        finally
        {
            await Database.DisposeAsync();
        }
    }
}
