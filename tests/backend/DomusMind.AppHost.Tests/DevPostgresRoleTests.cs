using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using Npgsql;
using Testcontainers.PostgreSql;

namespace DomusMind.AppHost.Tests;

/// <summary>
/// Runs the real development init script in a throwaway pgvector container (roles are cluster-wide, so the shared
/// DOMUSMIND_TEST_POSTGRES server is not used) and checks the isolation the AppHost relies on.
/// </summary>
public sealed class DevPostgresRoleTests : IAsyncLifetime
{
    private const string CorePassword = "core-test-password-1";
    private const string AgentsPassword = "agents-test-password-1";
    private const string RemovalsPassword = "removals-test-password-1";
    private PostgreSqlContainer container = null!;

    public async Task InitializeAsync()
    {
        var script = Path.Combine(RepositoryPaths.DevPostgres, "init.sh");
        var sql = Path.Combine(RepositoryPaths.DevPostgres, "init.sql");
        File.Exists(script).Should().BeTrue("the init script is part of the repository");
        File.Exists(sql).Should().BeTrue("the init script is part of the repository");
        container = new PostgreSqlBuilder("pgvector/pgvector:1.0.0-pg17")
            .WithEnvironment("DOMUSMIND_CORE_PASSWORD", CorePassword)
            .WithEnvironment("DOMUSMIND_AGENTS_PASSWORD", AgentsPassword)
            .WithEnvironment("DOMUSMIND_REMOVALS_PASSWORD", RemovalsPassword)
            .WithBindMount(script, "/docker-entrypoint-initdb.d/10-init.sh", AccessMode.ReadOnly)
            .WithBindMount(sql, "/dev-postgres/init.sql", AccessMode.ReadOnly)
            .Build();
        await container.StartAsync();
    }

    public Task DisposeAsync() => container.DisposeAsync().AsTask();

    private string Connect(string user, string password, string database) => new NpgsqlConnectionStringBuilder
    {
        Host = container.Hostname,
        Port = container.GetMappedPublicPort(5432),
        Username = user,
        Password = password,
        Database = database,
        Pooling = false,
    }.ConnectionString;

    private static async Task OpenAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
    }

    [Fact]
    public async Task Each_role_reaches_its_own_database()
    {
        await OpenAsync(Connect("domusmind_core", CorePassword, "domusmind"));
        await OpenAsync(Connect("domusmind_agents", AgentsPassword, "agents"));
    }

    [Fact]
    public async Task Core_role_is_refused_on_the_agents_database()
    {
        var act = () => OpenAsync(Connect("domusmind_core", CorePassword, "agents"));
        (await act.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be("42501");
    }

    [Fact]
    public async Task Agents_role_is_refused_on_the_core_database()
    {
        var act = () => OpenAsync(Connect("domusmind_agents", AgentsPassword, "domusmind"));
        (await act.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be("42501");
    }

    [Fact]
    public async Task Core_role_answers_a_vector_distance_query()
    {
        await using var connection = new NpgsqlConnection(Connect("domusmind_core", CorePassword, "domusmind"));
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT '[1,2,3]'::vector <-> '[1,2,4]'::vector", connection);
        Convert.ToDouble(await command.ExecuteScalarAsync()).Should().BeApproximately(1.0, 1e-6);
    }

    [Fact]
    public async Task Core_role_owns_its_database_and_can_create_schemas()
    {
        await using var connection = new NpgsqlConnection(Connect("domusmind_core", CorePassword, "domusmind"));
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("CREATE SCHEMA platform_probe; DROP SCHEMA platform_probe;", connection);
        await command.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task The_removals_role_reaches_only_the_removals_database()
    {
        await OpenAsync(Connect("domusmind_removals", RemovalsPassword, "removals"));
        var onCore = () => OpenAsync(Connect("domusmind_removals", RemovalsPassword, "domusmind"));
        (await onCore.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be("42501");
    }

    [Fact]
    public async Task The_core_role_is_refused_on_the_removals_database()
    {
        var act = () => OpenAsync(Connect("domusmind_core", CorePassword, "removals"));
        (await act.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be("42501");
    }

    [Fact]
    public async Task The_removals_role_owns_its_database_and_can_create_its_schema()
    {
        await using var connection = new NpgsqlConnection(Connect("domusmind_removals", RemovalsPassword, "removals"));
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("CREATE SCHEMA removals; DROP SCHEMA removals;", connection);
        await command.ExecuteNonQueryAsync();
    }
}
