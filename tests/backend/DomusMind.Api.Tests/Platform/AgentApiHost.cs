using DomusMind.Api.Tests.Languages;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.MealPlanning.Contracts;
using DomusMind.Modules.Tasks.Contracts;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using DomusMind.Agents.Contracts;
using DomusMind.Api;
using DomusMind.Api.OpenApi;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Infrastructure.Auth;
using DomusMind.Infrastructure.Messaging;
using DomusMind.Modules.Calendar;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Lists;
using DomusMind.Modules.ModelGateway;
using DomusMind.Modules.Platform;
using DomusMind.Tests.Shared;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Npgsql;

namespace DomusMind.Api.Tests.Platform;

/// <summary>One PostgreSQL database for the agent API tests (Testcontainers or DOMUSMIND_TEST_POSTGRES).</summary>
public sealed class AgentApiDatabase : IAsyncLifetime
{
    private string admin = string.Empty;
    private readonly string name = $"agent_api_tests_{Guid.NewGuid():N}";

    public string ConnectionString => new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString;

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
        PostgreSqlServer.ClearPool(ConnectionString);
        await using var connection = new NpgsqlConnection(admin);
        await connection.OpenAsync();
        await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)", connection);
        await drop.ExecuteNonQueryAsync();
    }
}

/// <summary>
/// The Platform module composed as in Program.cs: real dispatcher chain, real queue on PostgreSQL, real OpenAPI wiring,
/// a header-driven stand-in for the web session and a fixed household of two members. Every log entry is captured.
/// </summary>
internal sealed class AgentApiHost : IAsyncDisposable
{
    public const string ClientId = "agents-host-dev";
    public const string ClientSecret = "dev-only-client-secret-not-used-anywhere-else";
    public const string WorkTokenKey = "dev-only-work-token-key-with-more-than-32-bytes";

    public static readonly Guid Alice = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid Brian = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid Outsider = Guid.Parse("33333333-3333-3333-3333-333333333333");
    public static readonly Guid Carol = Guid.Parse("55555555-5555-5555-5555-555555555555");
    public static readonly Guid Household = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    public static readonly Guid OtherHousehold = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002");

    /// <summary>The platform operator of the test installation. Not a member of the household.</summary>
    public static readonly Guid Operator = Guid.Parse("44444444-4444-4444-4444-444444444444");

    private readonly WebApplication app;
    private readonly string[] connectionStrings;

    private AgentApiHost(WebApplication app, CapturingLoggerProvider logs, FakeTimeProvider? clock)
    {
        this.app = app;
        connectionStrings = app.Configuration.GetSection("ConnectionStrings").GetChildren()
            .Select(setting => setting.Value).OfType<string>().ToArray();
        Logs = logs;
        Clock = clock;
        Client = app.GetTestClient();
    }

    public HttpClient Client { get; }
    public CapturingLoggerProvider Logs { get; }
    public FakeTimeProvider? Clock { get; }
    public IServiceProvider Services => app.Services;

    /// <summary>A handler that sends requests to this core in memory, for another program (the agents host) to call it.</summary>
    public HttpMessageHandler CreateHandler() => app.GetTestServer().CreateHandler();

    public static async Task<AgentApiHost> StartAsync(
        AgentApiDatabase database,
        bool fakeClock = false,
        Dictionary<string, string?>? settings = null,
        bool gateway = false,
        string environment = "Production",
        Action<IServiceCollection>? configureServices = null,
        Func<WebApplication, Task>? configureApp = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.WebHost.UseTestServer();
        var configuration = new Dictionary<string, string?>
        {
            ["ConnectionStrings:domusmind"] = database.ConnectionString,
            ["Agents:ClientId"] = ClientId,
            ["Agents:ClientSecret"] = ClientSecret,
            ["Agents:WorkTokenKey"] = WorkTokenKey,
            ["Platform:Queue:ReaperInterval"] = "00:00:00.200",
            ["Platform:Operators:UserIds:0"] = Operator.ToString(),
        };
        foreach (var pair in settings ?? []) configuration[pair.Key] = pair.Value;
        builder.Configuration.AddInMemoryCollection(configuration);

        var logs = new CapturingLoggerProvider();
        builder.Logging.ClearProviders();
        builder.Logging.SetMinimumLevel(LogLevel.Trace);
        builder.Logging.AddProvider(logs);

        FakeTimeProvider? clock = null;
        if (fakeClock)
        {
            clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
            builder.Services.AddSingleton<TimeProvider>(clock);
        }

        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<ICurrentUser, CurrentUserAccessor>();
        builder.Services.AddScoped<IUserFamilyAccessReader, FixedHouseholds>();
        builder.Services.AddScoped<IHouseholdManagers, FixedManagers>();
        builder.Services.AddSingleton<IHouseholdReader, Roster>();
        builder.Services.AddScoped<ICommandDispatcher, CommandDispatcher>();
        builder.Services.AddScoped<IQueryDispatcher, QueryDispatcher>();
        builder.Services.AddListsPersistence(builder.Configuration);
        builder.Services.AddHouseholdListReads();
        builder.Services.AddSingleton<FixtureAgendaSources>();
        builder.Services.AddSingleton<DomusMind.Modules.Tasks.Contracts.ITaskReader>(services => services.GetRequiredService<FixtureAgendaSources>());
        builder.Services.AddSingleton<DomusMind.Modules.Lists.Contracts.ISharedTemporalListReader>(services => services.GetRequiredService<FixtureAgendaSources>());
        builder.Services.AddSingleton<DomusMind.Modules.MealPlanning.Contracts.IMealPlanAgendaReader>(services => services.GetRequiredService<FixtureAgendaSources>());
        builder.Services.AddAuthentication("WebTest")
            .AddScheme<AuthenticationSchemeOptions, WebSessionStandIn>("WebTest", _ => { });
        builder.Services.AddAuthorization();
        builder.Services.AddCalendarPersistence(builder.Configuration);
        builder.Services.AddCalendarPlanReader();
        builder.Services.AddSingleton<DomusMind.Modules.Calendar.Contracts.ICalendarExternalEntryReader, EmptyCalendars>();
        builder.Services.AddPlatformModule(builder.Configuration);
        if (gateway)
        {
            builder.Services.AddModelGatewayModule(builder.Configuration);
            builder.Services.AddScoped<DomusMind.Application.Abstractions.Security.IFamilyAuthorizationService, HouseholdAccess>();
        }
        configureServices?.Invoke(builder.Services);
        builder.Services.AddDomusMindOpenApi();

        var app = builder.Build();
        app.UseDomusMindExceptionHandler();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapPlatformEndpoints();
        if (gateway) app.MapModelGatewayEndpoints();
        await PlatformModule.MigratePlatformAsync(app.Services, CancellationToken.None);
        if (gateway) await ModelGatewayModule.MigrateModelGatewayAsync(app.Services, CancellationToken.None);
        await using (var connection = new NpgsqlConnection(database.ConnectionString))
        {
            await connection.OpenAsync();
            const string triggers = "DO $$ BEGIN IF to_regclass('platform.work_triggers') IS NOT NULL THEN TRUNCATE platform.work_triggers CASCADE; END IF; END $$";
            await using var truncate = new NpgsqlCommand(gateway
                ? $"TRUNCATE platform.work_items, platform.operator_notices, platform.settings CASCADE; {triggers}; DO $$ BEGIN IF to_regclass('models.model_calls') IS NOT NULL THEN TRUNCATE models.model_calls; END IF; END $$"
                : $"TRUNCATE platform.work_items, platform.operator_notices, platform.settings CASCADE; {triggers}", connection);
            await truncate.ExecuteNonQueryAsync();
        }

        if (configureApp is not null) await configureApp(app);
        await app.StartAsync();
        return new AgentApiHost(app, logs, clock);
    }

    public HttpRequestMessage AsMember(HttpMethod method, string uri, Guid user, object? body = null)
    {
        var request = new HttpRequestMessage(method, uri);
        request.Headers.Add("X-Test-User", user.ToString());
        if (body is not null) request.Content = JsonContent.Create(body);
        return request;
    }

    /// <summary>A signed-in member who also holds the operator role (the claim the Operation module uses).</summary>
    public HttpRequestMessage AsOperator(HttpMethod method, string uri, Guid user, object? body = null)
    {
        var request = AsMember(method, uri, user, body);
        request.Headers.Add("X-Test-Roles", "operator");
        return request;
    }

    public HttpRequestMessage WithBearer(HttpMethod method, string uri, string token, object? body = null)
    {
        var request = new HttpRequestMessage(method, uri);
        request.Headers.Authorization = new("Bearer", token);
        if (body is not null) request.Content = JsonContent.Create(body);
        return request;
    }

    public async Task<Guid> PostRequestAsync(Guid member, string text)
    {
        var response = await Client.SendAsync(AsMember(HttpMethod.Post, "/api/agent-requests", member, new { text }));
        response.EnsureSuccessStatusCode();
        using var json = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("id").GetGuid();
    }

    public async Task<string> ClientTokenAsync()
    {
        var response = await Client.PostAsJsonAsync("/api/agent/token", new AgentTokenRequest(ClientId, ClientSecret));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AgentTokenResponse>())!.AccessToken;
    }

    /// <summary>Claims with a fresh client token. Returns null when the long poll ends with no item (204).</summary>
    public async Task<ClaimWorkResponse?> ClaimAsync(int waitSeconds = 0, string? clientToken = null)
    {
        clientToken ??= await ClientTokenAsync();
        var response = await Client.SendAsync(WithBearer(HttpMethod.Post, $"/api/agent/work/claim?wait={waitSeconds}", clientToken, new ClaimWorkRequest("host-test")));
        if (response.StatusCode == System.Net.HttpStatusCode.NoContent) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ClaimWorkResponse>();
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        try
        {
            await app.StopAsync();
            await app.DisposeAsync();
        }
        finally
        {
            foreach (var connectionString in connectionStrings) PostgreSqlServer.ClearPool(connectionString);
        }
    }

    private sealed class FixedHouseholds(IConfiguration settings) : IUserFamilyAccessReader
    {
        public Task<Guid?> GetFamilyIdForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Guid?>(userId == Alice || userId == Brian || userId == Operator ? Household : userId == Carol ? (settings.GetValue<bool>("Tests:ChildInHousehold") ? Household : OtherHousehold) : null);
    }

    /// <summary>Alice manages the household; Brian is an adult member who does not.</summary>
    private sealed class FixedManagers : IHouseholdManagers
    {
        public Task<bool> IsManagerAsync(Guid userId, CancellationToken cancellationToken = default) => Task.FromResult(userId == Alice);
    }

    private sealed class EmptyCalendars : DomusMind.Modules.Calendar.Contracts.ICalendarExternalEntryReader
    {
        public Task<IReadOnlyList<DomusMind.Modules.Calendar.Contracts.ExternalCalendarEntryRecord>> GetEntriesAsync(
            IReadOnlyCollection<Guid> members, DateOnly start, DateOnly end, CancellationToken ct,
            Guid? privateOwner = null, bool includeGoogleCalendarEntries = true) =>
            Task.FromResult<IReadOnlyList<DomusMind.Modules.Calendar.Contracts.ExternalCalendarEntryRecord>>([]);

        public Task<IReadOnlyList<Guid>> GetMembersWithStoppedCalendarsAsync(IReadOnlyCollection<Guid> members,
            CancellationToken ct, bool includeGoogleCalendarEntries = true, Guid? privateOwner = null) => Task.FromResult<IReadOnlyList<Guid>>([]);
    }

    private sealed class Roster(IConfiguration settings) : IHouseholdReader
    {
        private static readonly HouseholdMember[] Main =
        [
            new(Guid.NewGuid(), "Alice", "Alice", AgentApiHost.Alice, "Adult", true),
            new(Guid.NewGuid(), "Brian", "Brian", AgentApiHost.Brian, "Adult", false),
            new(Guid.NewGuid(), "Oscar", "Oscar", AgentApiHost.Operator, "Adult", false),
        ];
        private static readonly HouseholdMember[] Other =
        [
            new(Guid.NewGuid(), "Carol", "Carol", AgentApiHost.Carol, "Child", false),
        ];

        public Task<IReadOnlyList<HouseholdMember>?> GetMembersAsync(Guid familyId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<HouseholdMember>?>(familyId == AgentApiHost.Household ? (settings.GetValue<bool>("Tests:ChildInHousehold") ? [.. Main, .. Other] : Main)
                : familyId == AgentApiHost.OtherHousehold && !settings.GetValue<bool>("Tests:ChildInHousehold") ? Other : null);

        public async Task<HouseholdMember?> FindMemberByAccountAsync(Guid familyId, Guid userId, CancellationToken cancellationToken) =>
            (await GetMembersAsync(familyId, cancellationToken))?.SingleOrDefault(member => member.AuthUserId == userId);

        public Task<HouseholdMember?> FindMemberAsync(Guid familyId, Guid memberId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<HouseholdMember?> FindMemberAsync(Guid memberId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<HouseholdMember?> FindMemberByAccountAsync(Guid userId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public async Task<bool> HasMemberAsync(Guid familyId, Guid memberId, CancellationToken cancellationToken) =>
            (await GetMembersAsync(familyId, cancellationToken))?.Any(member => member.Id == memberId) == true;

        public Task<HouseholdSettings?> GetSettingsAsync(Guid familyId, CancellationToken cancellationToken) =>
            Task.FromResult<HouseholdSettings?>(new HouseholdSettings(settings["Tests:HouseholdTimeZone"], null, "en", null));
    }

    private sealed class WebSessionStandIn(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Guid.TryParse(Request.Headers["X-Test-User"], out var user))
                return Task.FromResult(AuthenticateResult.NoResult());
            var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, user.ToString()) };
            foreach (var role in Request.Headers["X-Test-Roles"].ToString().Split(',', StringSplitOptions.RemoveEmptyEntries))
                claims.Add(new Claim(ClaimTypes.Role, role.Trim()));
            var identity = new ClaimsIdentity(claims, Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
    }
}

internal sealed class FixtureAgendaSources(IConfiguration configuration, IHouseholdReader roster)
    : ITaskReader, ISharedTemporalListReader, IMealPlanAgendaReader
{
    private bool Seeded => configuration["Tests:AgendaFixture"] == "true";

    public Task<IReadOnlyList<TaskItem>> ListAsync(Guid familyId, TaskListFilter filter, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<TaskItem>>(Seeded && filter.DueFrom is { } date
            ? [new(Guid.NewGuid(), familyId, "Pack fruit", date, new TimeOnly(8, 15), "Pending", "", null, null)] : []);

    public Task<IReadOnlyList<RoutineItem>> ListRoutinesAsync(Guid familyId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<RoutineItem>>([]);

    public async Task<IReadOnlyList<RoutineOccurrence>> ListRoutineOccurrencesAsync(Guid familyId, DateOnly from, DateOnly to, CancellationToken ct)
    {
        if (configuration["Tests:PlanConflicts"] == "True")
        {
            var actor = await roster.FindMemberByAccountAsync(familyId, AgentApiHost.Alice, ct);
            return [new(from, Guid.NewGuid(), "Training", "Members", "", "Daily", new(19, 30), new(21, 0), [actor!.Id])];
        }
        if (!Seeded) return [];
        var person = (await roster.GetMembersAsync(familyId, ct))!.Single(member => member.AuthUserId == AgentApiHost.Brian);
        List<RoutineOccurrence> routines = [new(from, Guid.NewGuid(), "Daily routine", "Members", "", "Daily", null, null, [person.Id])];
        if (from.DayOfWeek == DayOfWeek.Monday)
        {
            var id = Guid.NewGuid();
            routines.Add(new(from, id, "Swimming", "Members", "", "Weekly", new TimeOnly(9, 0), null, [person.Id], from));
            routines.Add(new(from, id, "Swimming", "Members", "", "Weekly", new TimeOnly(11, 0), null, [person.Id], from.AddDays(1), true));
        }
        if (from.DayOfWeek == DayOfWeek.Tuesday)
            routines.Add(new(from, Guid.NewGuid(), "Tuesday only", "Members", "", "Weekly", null, null, [person.Id]));
        return routines;
    }

    public Task<IReadOnlyCollection<Guid>> GetExistingTaskIdsAsync(Guid familyId, IReadOnlyCollection<Guid> taskIds, CancellationToken ct) =>
        Task.FromResult<IReadOnlyCollection<Guid>>([]);

    public Task<IReadOnlyList<TemporalListItem>> ReadSharedAsync(Guid familyId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<TemporalListItem>>([]);

    public Task<MealPlansForAgendaResponse> ReadAsync(Guid familyId, DateOnly weekStart, CancellationToken ct) =>
        Task.FromResult(new MealPlansForAgendaResponse([]));
}

/// <summary>Every account of the fixture belongs to its one household.</summary>
internal sealed class HouseholdAccess : DomusMind.Application.Abstractions.Security.IFamilyAuthorizationService
{
    public Task<bool> CanAccessFamilyAsync(Guid userId, Guid familyId, CancellationToken cancellationToken = default) =>
        Task.FromResult(familyId == AgentApiHost.Household);
}
