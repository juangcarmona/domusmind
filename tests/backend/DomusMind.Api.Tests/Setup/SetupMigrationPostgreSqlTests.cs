using DomusMind.Api.Tests.Languages;
using DomusMind.Infrastructure.Auth;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Setup;
using DomusMind.Modules.Setup.Persistence;
using DomusMind.Tests;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace DomusMind.Api.Tests.Setup;

public sealed class SetupMigrationPostgreSqlTests
{
    [Fact]
    public async Task InitializeSystem_leaves_an_auth_account_if_the_setup_write_fails()
    {
        await using var database = await MigratedTestDatabase.CreateAsync(await PostgreSqlServer.AdminConnectionStringAsync());
        var coreOptions = new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(database.ConnectionString).Options;
        var setupOptions = new DbContextOptionsBuilder<SetupDbContext>().UseNpgsql(database.ConnectionString,
            x => x.MigrationsHistoryTable("__EFMigrationsHistory", "setup")).Options;

        await using var setup = new SetupDbContext(setupOptions);
        await setup.Database.MigrateAsync();
        await Execute(database.ConnectionString,
            "ALTER TABLE setup.system_initialization ADD CONSTRAINT fixture_reject_initialization CHECK (false)");

        const string email = "partial-initialization@example.invalid";
        await using (var core = new DomusMindDbContext(coreOptions))
        {
            var handler = new InitializeSystemCommandHandler(new SystemInitializationRepository(setup),
                new AuthUserRepository(core), new PasswordHasher());
            await handler.Handle(new InitializeSystemCommand(email, "SyntheticPassword123!", null), default);
        }

        await using var observed = new DomusMindDbContext(coreOptions);
        Assert.NotNull(await new AuthUserRepository(observed).FindByEmailAsync(email, default));
        Assert.Equal(0, await Scalar(database.ConnectionString, "SELECT count(*) FROM setup.system_initialization"));
    }

    [Fact]
    public async Task Migration_preserves_the_initialization_row_and_Down_restores_it()
    {
        var admin = await PostgreSqlServer.AdminConnectionStringAsync();
        var name = $"setup_test_{Guid.NewGuid():N}";
        await Execute(admin, $"CREATE DATABASE \"{name}\"");
        var connection = new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString;
        try
        {
            await using var core = new DomusMindDbContext(new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(connection).Options);
            await core.Database.MigrateAsync("20261222204611_DocumentSynopses");
            await Execute(connection, "INSERT INTO public.system_initialization (\"Id\", \"InitializedAtUtc\") VALUES (1, '2026-01-01T00:00:00Z')");
            await core.Database.MigrateAsync();
            var options = new DbContextOptionsBuilder<SetupDbContext>().UseNpgsql(connection,
                x => x.MigrationsHistoryTable("__EFMigrationsHistory", "setup")).Options;
            await using var setup = new SetupDbContext(options);
            await setup.Database.MigrateAsync();
            Assert.Equal(1, await Scalar(connection, "SELECT count(*) FROM setup.system_initialization"));
            Assert.False(setup.Database.HasPendingModelChanges());
            Assert.False(core.Database.HasPendingModelChanges());
            await setup.GetService<IMigrator>().MigrateAsync("0");
            Assert.Equal(1, await Scalar(connection, "SELECT count(*) FROM public.system_initialization"));
        }
        finally
        {
            NpgsqlConnection.ClearAllPools();
            await Execute(admin, $"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)");
        }
    }

    private static async Task Execute(string connection, string sql)
    {
        await using var db = new NpgsqlConnection(connection);
        await db.OpenAsync();
        await using var command = new NpgsqlCommand(sql, db);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<long> Scalar(string connection, string sql)
    {
        await using var db = new NpgsqlConnection(connection);
        await db.OpenAsync();
        await using var command = new NpgsqlCommand(sql, db);
        return (long)(await command.ExecuteScalarAsync())!;
    }
}
