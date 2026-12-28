using DomusMind.Agents.Host.Persistence;
using DomusMind.Agents.Host.Skills;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace DomusMind.Agents.Host.Tests.Skills;

/// <summary>A migrated agents database with the real skill store and seeder on it, without the rest of the host.</summary>
internal sealed class SkillStoreHost : IAsyncDisposable
{
    private readonly ServiceProvider provider;
    private readonly string connectionString;
    private readonly string? tempRoot;

    private SkillStoreHost(ServiceProvider provider, string connectionString, string? tempRoot)
    {
        this.provider = provider;
        this.connectionString = connectionString;
        this.tempRoot = tempRoot;
    }

    public SkillStore Store => provider.GetRequiredService<SkillStore>();
    public SkillVerifier Verifier => provider.GetRequiredService<SkillVerifier>();
    public SkillCaseLoader Cases => provider.GetRequiredService<SkillCaseLoader>();
    public SkillSeeder Seeder => provider.GetRequiredService<SkillSeeder>();
    public string SkillsRoot => tempRoot ?? string.Empty;

    /// <summary>Starts on the database. With <paramref name="files"/> the seed root is a temporary folder holding exactly those files (relative path, text).</summary>
    public static Task<SkillStoreHost> StartAsync(AgentsDatabase database, params (string Path, string Text)[] files) =>
        StartAsync(database, new ScriptedVerifierModel(), files);

    /// <summary>As above, with the scripted model the verifier runs its cases on. Nothing in this host can reach a core.</summary>
    public static async Task<SkillStoreHost> StartAsync(AgentsDatabase database, IVerifierModel model, params (string Path, string Text)[] files)
    {
        string? root = null;
        if (files.Length > 0)
        {
            root = Directory.CreateTempSubdirectory("skill-seed-").FullName;
            foreach (var (path, text) in files)
            {
                var full = Path.Combine(root, path);
                Directory.CreateDirectory(Path.GetDirectoryName(full)!);
                await File.WriteAllTextAsync(full, text);
            }
        }

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(TimeProvider.System);
        services.Configure<AgentsHostOptions>(o => o.SkillsRoot = root ?? string.Empty);
        services.AddDbContext<AgentsDbContext>(db => db.UseNpgsql(database.ConnectionString, n => n.MigrationsHistoryTable("__EFMigrationsHistory")));
        services.AddSingleton<SkillStore>();
        services.AddSingleton<SkillSeeder>();
        services.AddSingleton<SkillCaseLoader>();
        services.AddSingleton(model);
        services.AddSingleton<SkillVerifier>();
        var provider = services.BuildServiceProvider();
        await using (var scope = provider.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<AgentsDbContext>().Database.MigrateAsync();
        return new SkillStoreHost(provider, database.ConnectionString, root);
    }

    public AsyncServiceScope Scope() => provider.CreateAsyncScope();

    public async Task<int> ExecuteAsync(string sql, params (string Name, object? Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return await command.ExecuteNonQueryAsync();
    }

    public async Task<T> ScalarAsync<T>(string sql, params (string Name, object? Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return (T)(await command.ExecuteScalarAsync())!;
    }

    public async ValueTask DisposeAsync()
    {
        await provider.DisposeAsync();
        if (tempRoot is not null) Directory.Delete(tempRoot, true);
    }
}
