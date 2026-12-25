using Npgsql;
using Testcontainers.PostgreSql;

namespace DomusMind.Knowledge.Tests;

/// <summary>
/// One PostgreSQL server for the collection. With DOMUSMIND_TEST_POSTGRES set it creates throwaway databases on that
/// server; otherwise it starts one pgvector Testcontainer. Either way the tests run: nothing is skipped.
/// </summary>
public sealed class TestServer : IAsyncLifetime
{
    private PostgreSqlContainer? container;
    private string adminConnection = string.Empty;
    private readonly List<string> created = [];

    public async Task InitializeAsync()
    {
        var shared = Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES");
        if (!string.IsNullOrWhiteSpace(shared))
        {
            adminConnection = shared;
            return;
        }

        container = new PostgreSqlBuilder("pgvector/pgvector:pg17").Build();
        await container.StartAsync();
        adminConnection = container.GetConnectionString();
    }

    /// <summary>Creates an empty database with the given purpose and returns its connection string.</summary>
    public async Task<string> CreateDatabaseAsync(string purpose)
    {
        var name = $"{purpose}_tests_{Guid.NewGuid():N}";
        await using var admin = new NpgsqlConnection(adminConnection);
        await admin.OpenAsync();
        await using var create = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", admin);
        await create.ExecuteNonQueryAsync();
        created.Add(name);
        // No pooling: each test has its own database and so its own pool, and idle pooled connections of finished tests
        // exhausted max_connections of the shared server ("too many clients") while the collection was still running.
        return new NpgsqlConnectionStringBuilder(adminConnection) { Database = name, Pooling = false }.ConnectionString;
    }

    public async Task DisposeAsync()
    {
        if (container is not null)
        {
            await container.DisposeAsync();
            return;
        }

        NpgsqlConnection.ClearAllPools();
        await using var admin = new NpgsqlConnection(adminConnection);
        await admin.OpenAsync();
        foreach (var name in created)
        {
            await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)", admin);
            drop.CommandTimeout = 180;
            await drop.ExecuteNonQueryAsync();
        }
    }
}

[CollectionDefinition(Name)]
public sealed class ServerCollection : ICollectionFixture<TestServer>
{
    public const string Name = "knowledge-server";
}

internal static class Sql
{
    public static async Task<T?> ScalarAsync<T>(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        var value = await command.ExecuteScalarAsync();
        return value is null or DBNull ? default : (T)Convert.ChangeType(value, typeof(T));
    }

    public static async Task<List<string>> ColumnAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var values = new List<string>();
        while (await reader.ReadAsync()) values.Add(reader.GetString(0));
        return values;
    }
}
