using DomusMind.Modules.Removals;
using DomusMind.Modules.Removals.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DomusMind.Api.Tests.Knowledge;

/// <summary>A ledger that cannot be read, as when its database is down.</summary>
internal sealed class UnreadableLedger : IRemovalLedger
{
    public Task<RemovalRecord> RecordAsync(NewRemoval removal, CancellationToken cancellationToken) => throw new NpgsqlException("the ledger database is down");

    public Task<IReadOnlyList<RemovalRecord>> ReadSinceAsync(long afterSequence, CancellationToken cancellationToken) => throw new NpgsqlException("the ledger database is down");

    public Task<IReadOnlyList<RemovalRecord>> ReadAllAsync(CancellationToken cancellationToken) => throw new NpgsqlException("the ledger database is down");
}

/// <summary>The removal ledger of the Knowledge endpoint tests: a database of its own next to the core database (ADR-0027).</summary>
internal static class KnowledgeLedgerSupport
{
    public static async Task<string> CreateLedgerDatabaseAsync(string coreConnection)
    {
        var name = $"ledger_api_tests_{Guid.NewGuid():N}";
        await using var connection = new NpgsqlConnection(coreConnection);
        await connection.OpenAsync();
        await using var create = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", connection);
        await create.ExecuteNonQueryAsync();
        return new NpgsqlConnectionStringBuilder(coreConnection) { Database = name }.ConnectionString;
    }

    public static IConfiguration Configuration(string core, string ledger) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:domusmind"] = core, ["ConnectionStrings:removals"] = ledger }).Build();

    public static void AddLedger(IServiceCollection services, IConfiguration configuration) => services.AddRemovalsModule(configuration);

    public static Task MigrateAsync(IServiceProvider services) => RemovalsModule.MigrateRemovalsAsync(services, CancellationToken.None);
}
