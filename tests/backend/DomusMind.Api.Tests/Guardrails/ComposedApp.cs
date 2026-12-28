using DomusMind.Api.Auth;
using DomusMind.Api.Tests.Languages;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DomusMind.Api.Tests.Guardrails;

/// <summary>
/// The real Program.cs on PostgreSQL. The guardrails inspect the services, models and endpoints it composes, so a module is covered
/// because the application uses it and not because a test names it.
/// </summary>
public sealed class ComposedApp : IAsyncLifetime
{
    internal const string AdministratorEmail = "administrator@example.test";
    internal const string AdministratorPassword = "Synthetic-Passw0rd!";

    private readonly List<string> _databases = [];
    private WebApplicationFactory<ProductionOriginBoundary>? _host;
    private string _admin = "";

    internal ServiceDescriptor[] Registrations { get; private set; } = [];

    internal IServiceProvider Services => _host!.Services;

    internal HttpClient CreateClient() => _host!.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    internal IReadOnlyList<RouteEndpoint> Endpoints =>
        [.. Services.GetServices<EndpointDataSource>().SelectMany(source => source.Endpoints).OfType<RouteEndpoint>()];

    public async Task InitializeAsync()
    {
        _admin = await PostgreSqlServer.AdminConnectionStringAsync();
        var core = await CreateDatabaseAsync("core");
        var ledger = await CreateDatabaseAsync("ledger");
        _host = new WebApplicationFactory<ProductionOriginBoundary>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:domusmind", core);
            builder.UseSetting("ConnectionStrings:removals", ledger);
            builder.UseSetting("BootstrapAdmin:Enabled", "true");
            builder.UseSetting("BootstrapAdmin:Email", AdministratorEmail);
            builder.UseSetting("BootstrapAdmin:Password", AdministratorPassword);
            builder.UseSetting("BootstrapAdmin:DisplayName", "Synthetic Administrator");
            builder.UseSetting("Jwt:SigningKey", "dev-only-signing-key-for-the-end-to-end-test-0001");
            builder.ConfigureServices(services => Registrations = [.. services]);
        });
        _ = Services;
    }

    public async Task DisposeAsync()
    {
        if (_host is not null) await _host.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        foreach (var database in _databases) await ExecuteAsync($"DROP DATABASE IF EXISTS \"{database}\" WITH (FORCE)");
    }

    private async Task<string> CreateDatabaseAsync(string purpose)
    {
        var name = $"{purpose}_guardrails_{Guid.NewGuid():N}";
        await ExecuteAsync($"CREATE DATABASE \"{name}\"");
        _databases.Add(name);
        return new NpgsqlConnectionStringBuilder(_admin) { Database = name }.ConnectionString;
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_admin);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class ComposedAppCollection : ICollectionFixture<ComposedApp>
{
    public const string Name = "Composed application guardrails";
}
