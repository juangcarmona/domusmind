using Npgsql;
using Testcontainers.PostgreSql;

namespace DomusMind.Platform.Tests;

/// <summary>
/// One PostgreSQL database for the whole test collection. With DOMUSMIND_TEST_POSTGRES set it creates a throwaway
/// database on that server; otherwise it starts a pgvector Testcontainer. Either way the tests run: nothing is skipped.
/// </summary>
public sealed class PlatformDatabase : IAsyncLifetime
{
    private PostgreSqlContainer? container;
    private string? adminConnection;
    private string? databaseName;

    public string ConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        var shared = Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES");
        if (!string.IsNullOrWhiteSpace(shared))
        {
            adminConnection = shared;
            databaseName = $"platform_tests_{Guid.NewGuid():N}";
            await using var admin = new NpgsqlConnection(shared);
            await admin.OpenAsync();
            await using var create = new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", admin);
            await create.ExecuteNonQueryAsync();
            ConnectionString = new NpgsqlConnectionStringBuilder(shared) { Database = databaseName }.ConnectionString;
            return;
        }

        container = new PostgreSqlBuilder("pgvector/pgvector:pg17").Build();
        await container.StartAsync();
        ConnectionString = container.GetConnectionString();
    }

    public async Task DisposeAsync()
    {
        if (container is not null)
        {
            await container.DisposeAsync();
            return;
        }

        if (adminConnection is null || databaseName is null) return;
        NpgsqlConnection.ClearAllPools();
        await using var admin = new NpgsqlConnection(adminConnection);
        await admin.OpenAsync();
        await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{databaseName}\" WITH (FORCE)", admin);
        await drop.ExecuteNonQueryAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class PlatformCollection : ICollectionFixture<PlatformDatabase>
{
    public const string Name = "platform-database";
}
