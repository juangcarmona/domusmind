using DomusMind.Api.Tests.Languages;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Infrastructure.Auth;
using DomusMind.Infrastructure.DependencyInjection;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Setup;
using DomusMind.Modules.Setup.Persistence;
using DomusMind.Tests;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DomusMind.Api.Tests.Setup;

public sealed class SetupMigrationPostgreSqlTests
{
    [Fact]
    public async Task InitializeSystem_leaves_an_auth_account_if_the_setup_write_fails()
    {
        await using var database = await MigratedTestDatabase.CreateAsync(await PostgreSqlServer.AdminConnectionStringAsync());
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:domusmind"] = database.ConnectionString,
        }).Build();
        await using var services = new ServiceCollection()
            .AddInfrastructure(configuration)
            .AddSetupModule(configuration)
            .AddScoped<IAuthUserRepository, AuthUserRepository>()
            .AddSingleton<IPasswordHasher, PasswordHasher>()
            .BuildServiceProvider();
        await SetupModule.MigrateSetupAsync(services, default);
        await Execute(database.ConnectionString,
            "ALTER TABLE setup.system_initialization ADD CONSTRAINT fixture_reject_initialization CHECK (false)");

        const string email = "partial-initialization@example.invalid";
        await using (var scope = services.CreateAsyncScope())
        {
            var dispatcher = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();
            await dispatcher.Dispatch(new InitializeSystemCommand(email, "SyntheticPassword123!", null));
        }

        await using var observed = services.CreateAsyncScope();
        Assert.NotNull(await observed.ServiceProvider.GetRequiredService<IAuthUserRepository>().FindByEmailAsync(email, default));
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
            PostgreSqlServer.ClearPool(connection);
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
