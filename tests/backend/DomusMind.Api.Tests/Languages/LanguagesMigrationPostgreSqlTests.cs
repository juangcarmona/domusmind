using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Languages;
using DomusMind.Modules.Languages.Contracts;
using DomusMind.Modules.Languages.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using Xunit.Sdk;

namespace DomusMind.Api.Tests.Languages;

/// <summary>
/// ADR-0023: the Languages module owns the schema "languages", its own DbContext and its own history table.
/// These tests run on a fresh database per test (the move migration addresses the "public" schema) and need
/// DOMUSMIND_TEST_POSTGRES. All rows are synthetic.
/// </summary>
public sealed class LanguagesMigrationPostgreSqlTests
{
    private const string LastCoreMigrationBeforeTheMove = "20261222204611_DocumentSynopses";

    private sealed class PostgreSqlFactAttribute : FactAttribute
    {
        public PostgreSqlFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES")))
                Skip = "DOMUSMIND_TEST_POSTGRES is not set.";
        }
    }

    private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly string admin = Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES")!;
        private readonly string name = $"languages_test_{Guid.NewGuid():N}";

        public string ConnectionString => new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString;

        public static async Task<TestDatabase> CreateAsync()
        {
            var db = new TestDatabase();
            await db.ExecuteAdminAsync($"CREATE DATABASE \"{db.name}\"");
            return db;
        }

        public DomusMindDbContext Core() =>
            new(new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(ConnectionString).Options);

        public LanguagesDbContext Module() =>
            new(LanguagesPersistence.Options(ConnectionString));

        public ServiceProvider Services()
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:domusmind"] = ConnectionString })
                .Build();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddLanguagesPersistence(configuration);
            return services.BuildServiceProvider();
        }

        public async Task<T?> ScalarAsync<T>(string sql)
        {
            await using var connection = new NpgsqlConnection(ConnectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            var value = await command.ExecuteScalarAsync();
            return value is null or DBNull ? default : (T)Convert.ChangeType(value, typeof(T));
        }

        public async Task ExecuteAsync(string sql)
        {
            await using var connection = new NpgsqlConnection(ConnectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync();
        }

        public async ValueTask DisposeAsync()
        {
            NpgsqlConnection.ClearAllPools();
            await ExecuteAdminAsync($"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)");
        }

        private async Task ExecuteAdminAsync(string sql)
        {
            await using var connection = new NpgsqlConnection(admin);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync();
        }
    }

    private const string InsertSyntheticRows = """
        INSERT INTO public.supported_languages (code, culture, display_name, native_display_name, is_default, is_active, sort_order)
        VALUES ('en', 'en-GB', 'English', 'English', true, true, 1),
               ('fr', 'fr-FR', 'French', 'Fran' || chr(231) || 'ais', false, true, 2),
               ('xx', 'xx-XX', 'Retired test language', 'Retired', false, false, 3)
        """;

    private static async Task MigrateCoreBeforeTheMove(TestDatabase database)
    {
        await using var core = database.Core();
        await core.GetService<IMigrator>().MigrateAsync(LastCoreMigrationBeforeTheMove);
    }

    [PostgreSqlFact]
    public async Task Core_then_module_migration_moves_the_rows_from_public_to_the_languages_schema()
    {
        await using var database = await TestDatabase.CreateAsync();
        await MigrateCoreBeforeTheMove(database);
        await database.ExecuteAsync(InsertSyntheticRows);

        await using (var core = database.Core()) await core.Database.MigrateAsync();
        await using (var module = database.Module()) await module.Database.MigrateAsync();

        (await database.ScalarAsync<long>("SELECT count(*) FROM languages.supported_languages")).Should().Be(3);
        (await database.ScalarAsync<string>("SELECT native_display_name FROM languages.supported_languages WHERE code = 'fr'"))
            .Should().Be("Fran\u00e7ais");
        (await database.ScalarAsync<string>("SELECT to_regclass('public.supported_languages')::text")).Should().BeNull();

        await using var reading = database.Module();
        (await reading.SupportedLanguages.CountAsync()).Should().Be(3);
    }

    [PostgreSqlFact]
    public async Task The_module_history_table_lives_in_the_languages_schema()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using (var module = database.Module()) await module.Database.MigrateAsync();

        (await database.ScalarAsync<string>("SELECT to_regclass('languages.\"__EFMigrationsHistory\"')::text")).Should().NotBeNull();
        (await database.ScalarAsync<long>("SELECT count(*) FROM languages.\"__EFMigrationsHistory\"")).Should().BeGreaterThan(0);

        await using var core = database.Core();
        await core.Database.MigrateAsync();
        (await database.ScalarAsync<long>("SELECT count(*) FROM public.\"__EFMigrationsHistory\" WHERE \"MigrationId\" LIKE '%Language%'"))
            .Should().Be(1, "only the no-op core migration mentions Languages; the module history is separate");
    }

    [PostgreSqlFact]
    public async Task Down_moves_the_table_and_its_rows_back_to_public()
    {
        await using var database = await TestDatabase.CreateAsync();
        await MigrateCoreBeforeTheMove(database);
        await database.ExecuteAsync(InsertSyntheticRows);
        await using (var core = database.Core()) await core.Database.MigrateAsync();
        await using var module = database.Module();
        await module.Database.MigrateAsync();

        await module.GetService<IMigrator>().MigrateAsync("0");

        (await database.ScalarAsync<long>("SELECT count(*) FROM public.supported_languages")).Should().Be(3);
        (await database.ScalarAsync<string>("SELECT to_regclass('languages.supported_languages')::text")).Should().BeNull();
    }

    [PostgreSqlFact]
    public async Task An_empty_database_migrates_core_then_module_and_the_table_is_empty()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using (var core = database.Core()) await core.Database.MigrateAsync();
        await using (var module = database.Module()) await module.Database.MigrateAsync();

        (await database.ScalarAsync<long>("SELECT count(*) FROM languages.supported_languages")).Should().Be(0);
    }

    [PostgreSqlFact]
    public async Task The_module_migrates_on_a_database_that_never_had_the_core_table()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using (var module = database.Module()) await module.Database.MigrateAsync();

        (await database.ScalarAsync<long>("SELECT count(*) FROM languages.supported_languages")).Should().Be(0);
    }

    [PostgreSqlFact]
    public async Task Neither_context_has_pending_model_changes()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using var core = database.Core();
        await using var module = database.Module();

        core.Database.HasPendingModelChanges().Should().BeFalse();
        module.Database.HasPendingModelChanges().Should().BeFalse();
    }

    [PostgreSqlFact]
    public async Task Migrate_seed_and_reader_serve_the_seven_default_languages_and_the_seed_is_idempotent()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using var services = database.Services();

        await LanguagesModule.MigrateLanguagesAsync(services, CancellationToken.None);
        await LanguagesModule.SeedLanguagesAsync(services, CancellationToken.None);
        await LanguagesModule.SeedLanguagesAsync(services, CancellationToken.None);

        using var scope = services.CreateScope();
        var reader = scope.ServiceProvider.GetRequiredService<ISupportedLanguageReader>();
        var active = await reader.GetActiveAsync();
        active.Select(l => l.Code).Should().Equal("en", "de", "es", "fr", "it", "ja", "zh");
        (await reader.IsActiveAsync("fr")).Should().BeTrue();
        (await reader.IsActiveAsync("xx")).Should().BeFalse();
    }
}
