using Testcontainers.PostgreSql;
using Npgsql;

namespace DomusMind.Api.Tests.Languages;

/// <summary>
/// One PostgreSQL server for the migration tests. By default it is a Testcontainers container (pgvector image, as in
/// production, started once per test run and removed by the Testcontainers reaper). Setting DOMUSMIND_TEST_POSTGRES
/// points the tests at an existing server instead, for machines without a container runtime.
/// </summary>
internal static class PostgreSqlServer
{
    private const string Image = "pgvector/pgvector:pg17";

    private static readonly Lazy<Task<string>> AdminConnection = new(StartAsync);

    public static Task<string> AdminConnectionStringAsync() => AdminConnection.Value;

    // A connection string owns a pool even after its DbContexts/host are disposed.
    // Keep each isolated test database small; never clear another test's pool.
    internal static string LimitPool(string connectionString) =>
        new NpgsqlConnectionStringBuilder(connectionString) { MaxPoolSize = 5 }.ConnectionString;

    internal static void ClearPool(string connectionString)
    {
        using var connection = new NpgsqlConnection(connectionString);
        NpgsqlConnection.ClearPool(connection);
    }

    private static async Task<string> StartAsync()
    {
        var external = Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES");
        if (!string.IsNullOrWhiteSpace(external))
            return LimitPool(external);

        var container = new PostgreSqlBuilder(Image).Build();
        await container.StartAsync();
        return LimitPool(container.GetConnectionString());
    }
}
