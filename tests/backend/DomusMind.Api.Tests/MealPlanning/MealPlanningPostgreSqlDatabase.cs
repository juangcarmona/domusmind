using DomusMind.Api.Tests.Languages;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Lists.Persistence;
using DomusMind.Modules.MealPlanning.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DomusMind.Api.Tests.MealPlanning;

/// <summary>A throwaway PostgreSQL database with the core migrations applied and, on request, the module migrations.</summary>
internal sealed class MealPlanningPostgreSqlDatabase : IAsyncDisposable
{
    private readonly string admin;
    private readonly string name;

    private MealPlanningPostgreSqlDatabase(string admin, string name, string connectionString)
    {
        this.admin = admin;
        this.name = name;
        ConnectionString = connectionString;
    }

    public string ConnectionString { get; }

    public static async Task<MealPlanningPostgreSqlDatabase> CreateAsync(bool migrateModule)
    {
        var admin = await PostgreSqlServer.AdminConnectionStringAsync();
        var name = $"meal_planning_{Guid.NewGuid():N}";
        await ExecuteAsync(admin, $"CREATE DATABASE \"{name}\"");
        var connectionString = new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString;
        await using (var core = CreateCore(connectionString))
            await core.Database.MigrateAsync();
        if (migrateModule)
        {
            await using (var module = CreateModule(connectionString))
                await module.Database.MigrateAsync();
            await using (var lists = new ListsDbContext(ListsPersistence.Options(connectionString)))
                await lists.Database.MigrateAsync();
        }
        return new MealPlanningPostgreSqlDatabase(admin, name, connectionString);
    }

    public static DomusMindDbContext CreateCore(string connectionString) =>
        new(new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(connectionString).Options);

    public static MealPlanningDbContext CreateModule(string connectionString) =>
        new(MealPlanningPersistence.Options(connectionString));

    public async Task<long> CountAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return Convert.ToInt64(await command.ExecuteScalarAsync());
    }

    public async ValueTask DisposeAsync()
    {
        PostgreSqlServer.ClearPool(ConnectionString);
        await ExecuteAsync(admin, $"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)");
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
