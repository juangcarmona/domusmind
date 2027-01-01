using DomusMind.Api.Auth;
using DomusMind.Api.Tests.Calendar.Behaviours;
using DomusMind.Api.Tests.Languages;
using DomusMind.Api.Tests.Platform;
using DomusMind.Modules.Calendar.Integrations;
using DomusMind.Modules.Calendar.Integrations.Google;
using DomusMind.Modules.Platform.Agents.Gmail;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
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

    internal static readonly string SetupToken = new('s', 64);

    private readonly List<string> _databases = [];
    private WebApplicationFactory<ProductionOriginBoundary>? _host;
    private readonly DirectoryInfo _keys = Directory.CreateTempSubdirectory("guardrails-keys-");
    private string _admin = "";

    internal ServiceDescriptor[] Registrations { get; private set; } = [];

    internal IServiceProvider Services => _host!.Services;

    internal WebApplicationFactory<ProductionOriginBoundary> WithTestServices(Action<IServiceCollection> configure) =>
        _host!.WithWebHostBuilder(builder => builder.ConfigureTestServices(configure));

    internal HttpClient CreateClient() => _host!.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    internal IReadOnlyList<RouteEndpoint> Endpoints => EndpointsOf(Services);

    public async Task InitializeAsync()
    {
        _admin = await PostgreSqlServer.AdminConnectionStringAsync();
        var core = await CreateDatabaseAsync("core");
        var ledger = await CreateDatabaseAsync("ledger");
        _host = new PoolClearingApiFactory([core, ledger], builder =>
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
            builder.UseSetting("ExternalCalendarRefresh:JitterMaxSeconds", "0");
            // Tests request sync explicitly and must not race a startup refresh.
            builder.UseSetting("ExternalCalendarRefresh:StartupDelaySeconds", "86400");
            builder.UseSetting("Gmail:ClientId", "synthetic-gmail-client");
            builder.UseSetting("Gmail:ClientSecret", "synthetic-gmail-secret");
            builder.UseSetting("Gmail:AllowedRedirectUris:0", GmailConnectionBehaviours.Callback);

            builder.UseSetting("GoogleCalendar:ClientId", "synthetic-calendar-client");
            builder.UseSetting("GoogleCalendar:ClientSecret", "synthetic-calendar-secret");
            builder.UseSetting("GoogleCalendar:AllowedRedirectUris:0", GoogleCalendarBehaviours.Callback);
            builder.ConfigureTestServices(services =>
            {
                services.AddHttpClient<GmailOAuthClient>()
                    .ConfigurePrimaryHttpMessageHandler(() => new GmailConnectionBehaviours.Wire());
                services.AddHttpClient<GoogleCalendarOAuthClient>()
                    .ConfigurePrimaryHttpMessageHandler(() => new GoogleCalendarBehaviours.Wire());
                services.AddHttpClient<GoogleCalendarSnapshotClient>()
                    .ConfigurePrimaryHttpMessageHandler(() => new GoogleCalendarBehaviours.Wire());
            });
            // No test calls Microsoft: each one controls its own simulated account.
            builder.ConfigureTestServices(services => services.AddScoped<IExternalCalendarAuthService, SimulatedOutlook>()
                .AddScoped<IExternalCalendarProviderClient, SimulatedOutlook>());
        });
        _ = Services;
    }

    /// <summary>The endpoints of the same program with the settings of the released installation: Production behind an OIDC provider.</summary>
    internal async Task<IReadOnlyList<RouteEndpoint>> ProductionEndpointsAsync()
    {
        await using var host = await StartProductionAsync();
        return EndpointsOf(host.Services);
    }

    /// <summary>A new installation in Production, with its own databases, behind an OIDC provider that no test ever calls.</summary>
    internal async Task<WebApplicationFactory<ProductionOriginBoundary>> StartProductionAsync(Guid? operatorId = null)
    {
        var core = await CreateDatabaseAsync("core");
        var ledger = await CreateDatabaseAsync("ledger");
        return new PoolClearingApiFactory([core, ledger], builder =>
        {
            builder.UseEnvironment("Production");
            if (operatorId.HasValue) builder.UseSetting("Platform:Operators:UserIds:0", operatorId.Value.ToString());
            foreach (var (key, value) in new Dictionary<string, string>
            {
                ["ConnectionStrings:domusmind"] = core, ["ConnectionStrings:removals"] = ledger,
                ["Authentication:Mode"] = "oidc-bff", ["Bff:Authority"] = "https://identity.example.test", ["Bff:ClientId"] = "domusmind",
                ["Bff:ClientSecret"] = "synthetic-secret", ["Bff:SetupToken"] = SetupToken, ["Bff:Origin"] = "https://app.example.test",
                ["ReverseProxy:KnownProxies"] = "127.0.0.1", ["ReverseProxy:AllowedHosts"] = "app.example.test",
                ["Jwt:SigningKey"] = "production-like-signing-key-for-the-guardrails-0001", ["BootstrapAdmin:Enabled"] = "false",
                ["DataProtection:KeysPath"] = _keys.FullName,
            }) builder.UseSetting(key, value);
        });
    }

    private static IReadOnlyList<RouteEndpoint> EndpointsOf(IServiceProvider services) =>
        [.. services.GetServices<EndpointDataSource>().SelectMany(source => source.Endpoints).OfType<RouteEndpoint>()];

    public async Task DisposeAsync()
    {
        if (_host is not null) await _host.DisposeAsync();
        _keys.Delete(recursive: true);
        foreach (var database in _databases)
        {
            PostgreSqlServer.ClearPool(new NpgsqlConnectionStringBuilder(_admin) { Database = database }.ConnectionString);
            await ExecuteAsync($"DROP DATABASE IF EXISTS \"{database}\" WITH (FORCE)");
        }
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
