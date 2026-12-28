using System.Text.Json;
using DomusMind.Agents.Host;
using DomusMind.Api.Controllers;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Calendar;
using DomusMind.Api.Tests.ModelGateway;
using DomusMind.Api.Tests.Platform;
using DomusMind.Dev.ModelStub;
using DomusMind.Tests.Shared;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace DomusMind.Agents.Host.Tests;

/// <summary>One PostgreSQL database for the agents host, separate from the core's, as in the Aspire graph.</summary>
public sealed class AgentsDatabase : IAsyncLifetime
{
    private string admin = string.Empty;
    private readonly string name = $"agents_host_tests_{Guid.NewGuid():N}";

    public string ConnectionString => new NpgsqlConnectionStringBuilder(admin) { Database = name, Pooling = false }.ConnectionString;

    public async Task InitializeAsync()
    {
        admin = await DomusMind.Api.Tests.Languages.PostgreSqlServer.AdminConnectionStringAsync();
        await using var connection = new NpgsqlConnection(admin);
        await connection.OpenAsync();
        await using var create = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", connection);
        await create.ExecuteNonQueryAsync();
    }

    public async Task DisposeAsync()
    {
        NpgsqlConnection.ClearAllPools();
        await using var connection = new NpgsqlConnection(admin);
        await connection.OpenAsync();
        await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)", connection);
        await drop.ExecuteNonQueryAsync();
    }

    /// <summary>Every row of every table, as text, for marker searches.</summary>
    public async Task<string> DumpAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        var tables = new List<string>();
        await using (var list = new NpgsqlCommand(
            "SELECT table_schema || '.\"' || table_name || '\"' FROM information_schema.tables WHERE table_schema NOT IN ('pg_catalog','information_schema') AND table_type = 'BASE TABLE'", connection))
        await using (var reader = await list.ExecuteReaderAsync())
            while (await reader.ReadAsync()) tables.Add(reader.GetString(0));

        var text = new System.Text.StringBuilder();
        foreach (var table in tables)
        {
            text.AppendLine($"## {table}");
            await using var rows = new NpgsqlCommand($"SELECT t::text FROM {table} t", connection);
            await using var reader = await rows.ExecuteReaderAsync();
            while (await reader.ReadAsync()) text.AppendLine(reader.GetString(0));
        }

        return text.ToString();
    }

    public async Task<List<Dictionary<string, object?>>> RunsAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT * FROM runs ORDER BY started_at", connection);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<Dictionary<string, object?>>();
        while (await reader.ReadAsync())
        {
            var row = new Dictionary<string, object?>();
            for (var i = 0; i < reader.FieldCount; i++) row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            rows.Add(row);
        }

        return rows;
    }
}

internal sealed record RoundTripOptions(
    HttpMessageHandler? Upstream = null,
    TimeSpan? RequestDeadline = null,
    EndpointSetting? Endpoint = null,
    string Model = "dev-stub-1",
    Func<HttpRequestMessage, HttpResponseMessage?>? CoreFilter = null,
    string? SkillsRoot = null,
    Action<IServiceCollection>? HostServices = null,
    bool ReviewedSkillOptIn = false,
    bool IncludeCalendar = false,
    bool SeedAgenda = false);

/// <summary>
/// The whole round trip in one process: the core composed as in the Api tests (real queue, real gateway, real chain,
/// PostgreSQL), the real model stub as its endpoint, and the real agents host. Nothing between them is faked except
/// the network, which is in memory.
/// </summary>
internal sealed class RoundTrip : IAsyncDisposable
{
    public const string StubApiKey = "stub-key-for-the-round-trip-tests";
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly WebApplication stub;
    private readonly AgentsDatabase agentsDatabase;
    private readonly RoundTripOptions options;
    private WebApplication? host;

    private RoundTrip(AgentApiHost core, WebApplication stub, AgentsDatabase agentsDatabase, RoundTripOptions options)
    {
        Core = core;
        this.stub = stub;
        this.agentsDatabase = agentsDatabase;
        this.options = options;
    }

    public AgentApiHost Core { get; }
    public CapturingLoggerProvider HostLogs { get; } = new();
    public CapturingActivityListener Activities { get; } = new();
    public Guid Member => AgentApiHost.Alice;

    public static async Task<RoundTrip> StartAsync(AgentApiDatabase coreDatabase, AgentsDatabase agentsDatabase, RoundTripOptions? options = null)
    {
        options ??= new RoundTripOptions();
        var stub = ModelStubApp.Create([], builder =>
        {
            builder.WebHost.UseTestServer();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Stub:ApiKey"] = StubApiKey });
        });
        await stub.StartAsync();

        var endpoint = options.Endpoint ?? new EndpointSetting("dev-stub", "http://stub.test/v1", ["dev-stub-1"], IsStub: true, ApiKey: StubApiKey);
        var settings = EndpointSetting.Section([endpoint]);
        if (options.SeedAgenda)
        {
            settings["Tests:HouseholdTimeZone"] = "Europe/Madrid";
            settings["Tests:AgendaFixture"] = "true";
        }
        if (options.ReviewedSkillOptIn)
            foreach (var (key, value) in SkillApi.ReviewedVerifierSettings()) settings[key] = value;
        if (options.RequestDeadline is { } deadline) settings["Platform:Queue:RequestDeadline"] = deadline.ToString("c");
        var upstream = options.Upstream is null ? stub.GetTestServer().CreateHandler() : options.Upstream;
        if (options.Upstream is DelegatingHandler { InnerHandler: null } wrapper) wrapper.InnerHandler = stub.GetTestServer().CreateHandler();

        var core = await AgentApiHost.StartAsync(
            coreDatabase, settings: settings, gateway: true, environment: "Development",
            configureServices: services =>
            {
                services.ConfigureHttpClientDefaults(b => b.ConfigurePrimaryHttpMessageHandler(() => upstream));
                if (options.IncludeCalendar)
                    services.AddControllers().AddApplicationPart(typeof(AgentAgendaController).Assembly);
            },
            configureApp: options.IncludeCalendar ? async app =>
            {
                app.MapControllers();
                await using var coreStore = new DomusMindDbContext(
                    new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(coreDatabase.ConnectionString).Options);
                await coreStore.Database.MigrateAsync();
                await CalendarModule.MigrateCalendarAsync(app.Services, CancellationToken.None);
            } : null);
        return new RoundTrip(core, stub, agentsDatabase, options);
    }

    /// <summary>Starts the real agents host against the in-memory core. Call once.</summary>
    public async Task StartHostAsync()
    {
        host = AgentsHostApp.Create([], builder =>
        {
            builder.WebHost.UseTestServer();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Core:BaseUrl"] = "http://core.test",
                ["Core:ClientId"] = AgentApiHost.ClientId,
                ["Core:ClientSecret"] = AgentApiHost.ClientSecret,
                ["ConnectionStrings:agents"] = agentsDatabase.ConnectionString,
                ["Agents:HostId"] = "round-trip-host",
                ["Agents:Model"] = options.Model,
                ["Agents:HeartbeatInterval"] = "00:00:00.200",
                ["Agents:ClaimWait"] = "00:00:02",
                ["Agents:RetryDelay"] = "00:00:00.200",
                ["Agents:SkillsRoot"] = options.SkillsRoot ?? string.Empty,
            });
            builder.Services.ConfigureHttpClientDefaults(b => b.ConfigurePrimaryHttpMessageHandler(() => options.CoreFilter is { } filter ? new FilteringHandler(filter, Core.CreateHandler()) : Core.CreateHandler()));
            builder.Logging.ClearProviders();
            builder.Logging.SetMinimumLevel(LogLevel.Trace);
            builder.Logging.AddProvider(HostLogs);
            options.HostServices?.Invoke(builder.Services);
        });
        await host.StartAsync();
    }

    public async Task<JsonElement> WaitForAsync(Guid id, Func<JsonElement, bool> done, TimeSpan? timeout = null)
    {
        var until = DateTime.UtcNow + (timeout ?? Patience);
        JsonElement last = default;
        while (DateTime.UtcNow < until)
        {
            var response = await Core.Client.SendAsync(Core.AsMember(HttpMethod.Get, $"/api/agent-requests/{id}", Member));
            response.EnsureSuccessStatusCode();
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            last = json.RootElement.Clone();
            if (done(last)) return last;
            await Task.Delay(100);
        }

        throw new TimeoutException($"The request did not reach the expected state in {timeout ?? Patience}. Last answer: {last}");
    }

    public Task<JsonElement> WaitForStatusAsync(Guid id, string status, TimeSpan? timeout = null) =>
        WaitForAsync(id, r => r.GetProperty("status").GetString() == status, timeout);

    public async ValueTask DisposeAsync()
    {
        if (host is not null)
        {
            await host.StopAsync();
            await host.DisposeAsync();
        }

        await Core.DisposeAsync();
        await stub.DisposeAsync();
        Activities.Dispose();
    }
}

/// <summary>Sits between the agents host and the core in a test: it may answer a request itself (a proxy error, a refusal) or pass it on.</summary>
internal sealed class FilteringHandler(Func<HttpRequestMessage, HttpResponseMessage?> filter, HttpMessageHandler inner) : DelegatingHandler(inner)
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        filter(request) is { } answer ? Task.FromResult(answer) : base.SendAsync(request, cancellationToken);
}
