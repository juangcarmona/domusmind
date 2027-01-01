using System.Security.Cryptography;
using System.Text;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Documents.Persistence;
using DomusMind.Modules.HouseholdAssets.Persistence;
using DomusMind.Modules.Calendar;
using DomusMind.Modules.MealPlanning;
using DomusMind.Modules.Lists;
using DomusMind.Modules.Chats.Persistence;
using DomusMind.Modules.Responsibilities.Persistence;
using DomusMind.Modules.Family.Persistence;
using DomusMind.Modules.Tasks.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DomusMind.Tests;

/// <summary>
/// An isolated, fully migrated PostgreSQL database for one test. Applying every EF migration costs seconds of CPU, so
/// it happens once per run into a template database (named after the migrations assembly, so a changed schema never
/// reuses a stale template) and each test gets a cheap CREATE DATABASE ... TEMPLATE copy that it drops on dispose.
/// </summary>
public sealed class MigratedTestDatabase : IAsyncDisposable
{
    private static readonly SemaphoreSlim TemplateGate = new(1, 1);
    private static string? _template;

    private readonly string _admin;
    private readonly string _name;
    public string ConnectionString { get; }

    private MigratedTestDatabase(string admin, string name)
    {
        _admin = admin;
        _name = name;
        ConnectionString = new NpgsqlConnectionStringBuilder(admin) { Database = name, MaxPoolSize = 5 }.ConnectionString;
    }

    public static async Task<MigratedTestDatabase> CreateAsync(string admin)
    {
        admin = new NpgsqlConnectionStringBuilder(admin) { MaxPoolSize = 5 }.ConnectionString;
        var template = await EnsureTemplateAsync(admin);
        var name = "domusmind_t_" + Guid.NewGuid().ToString("N");
        await ExecuteAsync(admin, $"CREATE DATABASE \"{name}\" TEMPLATE \"{template}\"");
        return new MigratedTestDatabase(admin, name);
    }

    public async ValueTask DisposeAsync()
    {
        using var pool = new NpgsqlConnection(ConnectionString);
        NpgsqlConnection.ClearPool(pool);
        await ExecuteAsync(_admin, $"DROP DATABASE IF EXISTS \"{_name}\" WITH (FORCE)");
    }

    private static async Task<string> EnsureTemplateAsync(string admin)
    {
        if (_template is not null) return _template;
        await TemplateGate.WaitAsync();
        try
        {
            if (_template is not null) return _template;
            var module = typeof(DomusMindDbContext).Assembly.ManifestModule.ModuleVersionId;
            var assetsModule = typeof(HouseholdAssetsDbContext).Assembly.ManifestModule.ModuleVersionId;
            var tasksModule = typeof(TasksDbContext).Assembly.ManifestModule.ModuleVersionId;
            var familyModule = typeof(FamilyDbContext).Assembly.ManifestModule.ModuleVersionId;
            var documentsModule = typeof(DocumentsDbContext).Assembly.ManifestModule.ModuleVersionId;
            var listsModule = typeof(ListsModule).Assembly.ManifestModule.ModuleVersionId;
            var calendarModule = typeof(CalendarModule).Assembly.ManifestModule.ModuleVersionId;
            var responsibilitiesModule = typeof(ResponsibilitiesDbContext).Assembly.ManifestModule.ModuleVersionId;
            var chatsModule = typeof(ChatsDbContext).Assembly.ManifestModule.ModuleVersionId;
            var mealsModule = typeof(MealPlanningModule).Assembly.ManifestModule.ModuleVersionId;
            var name = "domusmind_tpl_" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{module}:{assetsModule}:{documentsModule}:{listsModule}:{calendarModule}:{responsibilitiesModule}:{tasksModule}:{chatsModule}:{mealsModule}")))[..16].ToLowerInvariant();
            // The advisory lock also serializes other test processes that share this server.
            await using var lockConnection = new NpgsqlConnection(admin);
            await lockConnection.OpenAsync();
            await ExecuteAsync(lockConnection, "SELECT pg_advisory_lock(7420031)");
            try
            {
                if (!await ExistsAsync(lockConnection, name)) await BuildAsync(admin, lockConnection, name);
            }
            finally
            {
                await ExecuteAsync(lockConnection, "SELECT pg_advisory_unlock(7420031)");
            }
            return _template = name;
        }
        finally
        {
            TemplateGate.Release();
        }
    }

    // Built under a scratch name and renamed last, so an interrupted run never leaves a half-migrated template.
    private static async Task BuildAsync(string admin, NpgsqlConnection control, string name)
    {
        var scratch = name + "_building";
        await ExecuteAsync(control, $"DROP DATABASE IF EXISTS \"{scratch}\" WITH (FORCE)");
        await ExecuteAsync(control, $"CREATE DATABASE \"{scratch}\"");
        var connection = new NpgsqlConnectionStringBuilder(admin) { Database = scratch, MaxPoolSize = 5 }.ConnectionString;
        await using (var db = new DomusMindDbContext(new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(connection).Options))
            await db.Database.MigrateAsync();
        await using (var assets = new HouseholdAssetsDbContext(new DbContextOptionsBuilder<HouseholdAssetsDbContext>()
            .UseNpgsql(connection, npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", HouseholdAssetsDbContext.Schema)).Options))
            await assets.Database.MigrateAsync();
        await using (var documents = new DocumentsDbContext(new DbContextOptionsBuilder<DocumentsDbContext>()
            .UseNpgsql(connection, npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", DocumentsDbContext.Schema)).Options))
            await documents.Database.MigrateAsync();
        var lists = new ServiceCollection();
        lists.AddListsPersistence(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:domusmind"] = connection }).Build());
        await using (var provider = lists.BuildServiceProvider())
            await ListsModule.MigrateListsAsync(provider, CancellationToken.None);
        var calendar = new ServiceCollection();
        calendar.AddCalendarPersistence(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:domusmind"] = connection }).Build());
        await using (var provider = calendar.BuildServiceProvider())
            await CalendarModule.MigrateCalendarAsync(provider, CancellationToken.None);
        await using (var responsibilities = new ResponsibilitiesDbContext(ResponsibilitiesPersistence.Options(connection)))
            await responsibilities.Database.MigrateAsync();
        await using (var chats = new ChatsDbContext(ChatsPersistence.Options(connection)))
            await chats.Database.MigrateAsync();
        await using (var tasks = new TasksDbContext(new DbContextOptionsBuilder<TasksDbContext>()
            .UseNpgsql(connection, npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", TasksDbContext.Schema)).Options))
            await tasks.Database.MigrateAsync();
        await using (var family = new FamilyDbContext(FamilyPersistence.Options(connection)))
            await family.Database.MigrateAsync();
        var mealServices = new ServiceCollection();
        mealServices.AddMealPlanningPersistence(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:domusmind"] = connection }).Build());
        await using (var mealProvider = mealServices.BuildServiceProvider())
            await MealPlanningModule.MigrateMealPlanningAsync(mealProvider, CancellationToken.None);
        using var pool = new NpgsqlConnection(connection);
        NpgsqlConnection.ClearPool(pool);
        await ExecuteAsync(control, $"ALTER DATABASE \"{scratch}\" RENAME TO \"{name}\"");
    }

    private static async Task<bool> ExistsAsync(NpgsqlConnection connection, string name)
    {
        await using var command = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @n", connection);
        command.Parameters.AddWithValue("n", name);
        return await command.ExecuteScalarAsync() is not null;
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await ExecuteAsync(connection, sql);
    }

    private static async Task ExecuteAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
