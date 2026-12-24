using Testcontainers.PostgreSql;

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

    private static async Task<string> StartAsync()
    {
        var external = Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES");
        if (!string.IsNullOrWhiteSpace(external))
            return external;

        var container = new PostgreSqlBuilder(Image).Build();
        await container.StartAsync();
        return container.GetConnectionString();
    }
}
