using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using DomusMind.Agents.Host;
using DomusMind.Dev.ModelStub;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Tests.Shared;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace DomusMind.Agents.Host.Tests;

/// <summary>Switchable stand-in for the single grant seam (IAgentGrants): the request's member holds every tool until the test revokes it.</summary>
internal sealed class SwitchableGrants : IAgentGrants
{
    public volatile bool Revoked;

    public Task<RequestGrant?> GrantForAsync(Guid rootId, Guid member, CancellationToken cancellationToken) =>
        Task.FromResult(Revoked
            ? null
            : new RequestGrant(rootId, member, new HashSet<string>([ToolNames.SearchKnowledge, ToolNames.AskSpecialist, ToolNames.ReadSpecialistResult], StringComparer.Ordinal)));
}

/// <summary>
/// The model endpoint of the end-to-end runs. Owl's calls (the request lists <c>ask_specialist</c>) follow a script that
/// delegates two parts, reads both and writes one answer; the development stub does not call tools. Every other call
/// (a specialist part) goes to the real development stub, unless its question holds the failure marker.
/// </summary>
internal sealed class ScriptedModel : DelegatingHandler
{
    public const string FailureMarker = "FAILURE-MARKER";
    private readonly object gate = new();
    private readonly List<string> specialistQuestions = [];

    public TaskCompletionSource OwlFirstCall { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource? HoldOwlFirstCall { get; set; }
    public TaskCompletionSource? OwlAfterDelegation { get; set; }
    public TaskCompletionSource? HoldOwlAfterDelegation { get; set; }
    public TaskCompletionSource? HoldSpecialists { get; set; }
    public TaskCompletionSource SpecialistEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public string[] Questions { get; set; } = ["Which month does the boiler service contract renew?", "Where is the guarantee for the washing machine kept?"];
    public int OwlCalls;
    public Func<JsonElement, string>? TelegramPlan { get; set; }
    public Func<JsonElement, CancellationToken, Task<HttpResponseMessage>>? ChatScript { get; init; }

    public IReadOnlyList<string> SpecialistQuestions
    {
        get
        {
            lock (gate) return [.. specialistQuestions];
        }
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        using var json = JsonDocument.Parse(body);
        var root = json.RootElement;
        var tools = root.TryGetProperty("tools", out var list)
            ? list.EnumerateArray().Select(t => t.GetProperty("function").GetProperty("name").GetString()).ToHashSet()
            : [];
        var messages = root.GetProperty("messages").EnumerateArray().ToList();

        if (ChatScript is { } script)
            return await script(root, cancellationToken);

        if (TelegramPlan is { } plan)
            return Text(root.GetProperty("model").GetString()!, plan(root));

        if (tools.Contains(ToolNames.AskSpecialist))
            return await OwlAsync(root.GetProperty("model").GetString()!, messages, cancellationToken);

        var question = messages.Last(m => m.GetProperty("role").GetString() == "user").GetProperty("content").ToString();
        lock (gate) specialistQuestions.Add(question);
        SpecialistEntered.TrySetResult();
        if (HoldSpecialists is { } hold) await hold.Task.WaitAsync(cancellationToken);
        if (question.Contains(FailureMarker, StringComparison.Ordinal)) throw new HttpRequestException("The model endpoint is down.");
        return await base.SendAsync(request, cancellationToken);
    }

    private async Task<HttpResponseMessage> OwlAsync(string model, List<JsonElement> messages, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref OwlCalls);
        var results = messages.Where(m => m.GetProperty("role").GetString() == "tool").Select(m => m.GetProperty("content").ToString()).ToList();
        if (results.Count == 0)
        {
            OwlFirstCall.TrySetResult();
            if (HoldOwlFirstCall is { } hold) await hold.Task.WaitAsync(cancellationToken);
            return ToolCalls(model, Questions.Select((q, i) => ("ask_specialist", $$"""{"agent":"beaver","question":{{JsonSerializer.Serialize(q)}},"part":"part-{{i + 1}}"}""")));
        }

        var keys = results.Select(r => Regex.Match(r, @"Key: (d[0-9a-f]{32})")).Where(m => m.Success).Select(m => m.Groups[1].Value).ToList();
        if (keys.Count > 0 && !results.Any(r => r.Contains("Result from ", StringComparison.Ordinal) || r.Contains("is missing", StringComparison.Ordinal)))
        {
            OwlAfterDelegation?.TrySetResult();
            if (HoldOwlAfterDelegation is { } hold) await hold.Task.WaitAsync(cancellationToken);
            return ToolCalls(model, keys.Select(k => ("read_specialist_result", $$"""{"key":"{{k}}"}""")));
        }

        var missing = results.Where(r => r.Contains("is missing", StringComparison.Ordinal)).ToList();
        var found = results.Where(r => r.Contains("Result from ", StringComparison.Ordinal)).ToList();
        var text = new StringBuilder("Beaver found: ").Append(string.Join(" | ", found.Select(f => f[(f.IndexOf("Result from ", StringComparison.Ordinal) + "Result from ".Length)..].TrimEnd('"'))));
        if (missing.Count > 0) text.Append(" One part is missing, so this answer is not complete.");
        return Text(model, text.ToString());
    }

    internal static HttpResponseMessage ToolCalls(string model, IEnumerable<(string Name, string Arguments)> calls)
    {
        var entries = calls.Select((c, i) => new { id = $"call_{i}", type = "function", function = new { name = c.Name, arguments = c.Arguments } });
        return Answer(model, new { role = "assistant", content = (string?)null, tool_calls = entries }, "tool_calls");
    }

    internal static HttpResponseMessage Text(string model, string content) => Answer(model, new { role = "assistant", content }, "stop");

    private static HttpResponseMessage Answer(string model, object message, string finish)
    {
        var body = JsonSerializer.Serialize(new
        {
            id = "chatcmpl-script", @object = "chat.completion", created = 1, model,
            choices = new[] { new { index = 0, message, finish_reason = finish } },
            usage = new { prompt_tokens = 20, completion_tokens = 10, total_tokens = 30 },
        });
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }
}

/// <summary>
/// The real <c>Program.cs</c> of the core (real Platform, Model gateway, Knowledge and auth pipeline over PostgreSQL) with the
/// real agents host in the same process. The development stub is the model of the specialist parts; Owl's tool script is the
/// only scripted piece. Only the network is in memory.
/// </summary>
internal sealed class CoordinationTrip : IAsyncDisposable
{
    private const string Email = "owner@example.test";
    private const string Password = "Synthetic-Passw0rd!";
    public const string StubApiKey = "stub-key-for-the-coordination-tests";

    private readonly WebApplication stub;
    private readonly AgentsDatabase agentsDatabase;
    private readonly WebApplicationFactory<DomusMind.Api.Auth.ProductionOriginBoundary> core;
    private readonly List<string> databases;
    private WebApplication? host;

    private CoordinationTrip(WebApplication stub, AgentsDatabase agentsDatabase, WebApplicationFactory<DomusMind.Api.Auth.ProductionOriginBoundary> core, HttpClient member, string coreConnection, ScriptedModel model, SwitchableGrants grants, List<string> databases)
    {
        this.stub = stub;
        this.agentsDatabase = agentsDatabase;
        this.core = core;
        Member = member;
        CoreConnection = coreConnection;
        Model = model;
        Grants = grants;
        this.databases = databases;
    }

    public IServiceProvider CoreServices => core.Services;
    public HttpClient Member { get; }
    public string CoreConnection { get; }
    public ScriptedModel Model { get; }
    public SwitchableGrants Grants { get; }
    public CapturingLoggerProvider HostLogs { get; } = new();

    public static async Task<CoordinationTrip> StartAsync(AgentsDatabase agentsDatabase, ScriptedModel? model = null,
        Dictionary<string, string?>? settings = null, Action<IServiceCollection>? configure = null,
        bool onboardHousehold = true, HttpMessageHandler? upstream = null, bool useRealGrants = false)
    {
        model ??= new ScriptedModel();
        var stub = ModelStubApp.Create([], builder =>
        {
            builder.WebHost.UseTestServer();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Stub:ApiKey"] = StubApiKey });
        });
        await stub.StartAsync();
        model.InnerHandler = upstream ?? stub.GetTestServer().CreateHandler();

        var admin = await DomusMind.Api.Tests.Languages.PostgreSqlServer.AdminConnectionStringAsync();
        var coreDatabase = await CreateDatabaseAsync(admin, "core");
        var ledger = await CreateDatabaseAsync(admin, "ledger");
        var created = new[] { coreDatabase, ledger }.Select(c => new NpgsqlConnectionStringBuilder(c).Database!).ToList();
        var grants = new SwitchableGrants();
        var all = new Dictionary<string, string?>
        {
            ["ConnectionStrings:domusmind"] = coreDatabase,
            ["ConnectionStrings:removals"] = ledger,
            ["BootstrapAdmin:Enabled"] = "true",
            ["BootstrapAdmin:Email"] = Email,
            ["BootstrapAdmin:Password"] = Password,
            ["BootstrapAdmin:DisplayName"] = "Synthetic Owner",
            ["Jwt:SigningKey"] = "dev-only-signing-key-for-the-coordination-tests-01",
            ["Agents:ClientId"] = DomusMind.Api.Tests.Platform.AgentApiHost.ClientId,
            ["Agents:ClientSecret"] = DomusMind.Api.Tests.Platform.AgentApiHost.ClientSecret,
            ["Agents:WorkTokenKey"] = DomusMind.Api.Tests.Platform.AgentApiHost.WorkTokenKey,
            ["Platform:Queue:ReaperInterval"] = "00:00:00.200",
            ["Models:Endpoints:0:Name"] = "dev-stub",
            ["Models:Endpoints:0:BaseUrl"] = "http://stub.test/v1",
            ["Models:Endpoints:0:ApiKey"] = StubApiKey,
            ["Models:Endpoints:0:Kind"] = "Local",
            ["Models:Endpoints:0:IsStub"] = "true",
            ["Models:Endpoints:0:Models:0"] = "dev-stub-1",
        };
        foreach (var pair in settings ?? []) all[pair.Key] = pair.Value;

        var core = new WebApplicationFactory<DomusMind.Api.Auth.ProductionOriginBoundary>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            foreach (var pair in all) builder.UseSetting(pair.Key, pair.Value);
            builder.ConfigureServices(services =>
            {
                if (!useRealGrants) services.Replace(ServiceDescriptor.Singleton<IAgentGrants>(grants));
                services.ConfigureHttpClientDefaults(b => b.ConfigurePrimaryHttpMessageHandler(() => model));
                configure?.Invoke(services);
            });
        });
        var client = core.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new { email = Email, password = Password });
        login.EnsureSuccessStatusCode();
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (onboardHousehold)
        {
            using var household = await client.PostAsJsonAsync("/api/families", new { name = "Coordination fixture", primaryLanguageCode = "en" });
            household.EnsureSuccessStatusCode();
            var familyId = (await household.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("familyId").GetGuid();
            using var onboarding = await client.PostAsJsonAsync($"/api/families/{familyId}/onboarding",
                new { selfName = "Synthetic owner", additionalMembers = Array.Empty<object>() });
            onboarding.EnsureSuccessStatusCode();
        }
        return new CoordinationTrip(stub, agentsDatabase, core, client, coreDatabase, model, grants, created);
    }

    public async Task StartHostAsync(string model = "dev-stub-1")
    {
        host = AgentsHostApp.Create([], builder =>
        {
            builder.WebHost.UseTestServer();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Core:BaseUrl"] = "http://core.test",
                ["Core:ClientId"] = DomusMind.Api.Tests.Platform.AgentApiHost.ClientId,
                ["Core:ClientSecret"] = DomusMind.Api.Tests.Platform.AgentApiHost.ClientSecret,
                ["ConnectionStrings:agents"] = agentsDatabase.ConnectionString,
                ["Agents:HostId"] = "coordination-host",
                ["Agents:Model"] = model,
                ["Agents:HeartbeatInterval"] = "00:00:00.200",
                ["Agents:ClaimWait"] = "00:00:02",
                ["Agents:RetryDelay"] = "00:00:00.200",
                ["Agents:SpecialistPollInterval"] = "00:00:00.100",
                ["Agents:SpecialistWaitReserve"] = "00:00:05",
            });
            builder.Services.ConfigureHttpClientDefaults(b => b.ConfigurePrimaryHttpMessageHandler(() => core.Server.CreateHandler()));
            builder.Logging.ClearProviders();
            builder.Logging.SetMinimumLevel(LogLevel.Trace);
            builder.Logging.AddProvider(HostLogs);
        });
        await host.StartAsync();
    }

    public async Task<Guid> PostAsync(string text, string? idempotencyKey = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/agent-requests") { Content = JsonContent.Create(new { text }) };
        if (idempotencyKey is not null) request.Headers.Add("Idempotency-Key", idempotencyKey);
        var response = await Member.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.Accepted, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    public async Task<JsonElement> GetAsync(Guid id)
    {
        var response = await Member.GetAsync($"/api/agent-requests/{id}");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).Clone();
    }

    public async Task<JsonElement> WaitForAsync(Guid id, Func<JsonElement, bool> done, TimeSpan? timeout = null)
    {
        var until = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(40));
        JsonElement last = default;
        while (DateTime.UtcNow < until)
        {
            last = await GetAsync(id);
            if (done(last)) return last;
            await Task.Delay(100);
        }

        throw new TimeoutException($"The request did not reach the expected state. Last answer: {last}");
    }

    public async Task<long> CountAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(CoreConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return Convert.ToInt64(await command.ExecuteScalarAsync());
    }

    private static async Task<string> CreateDatabaseAsync(string admin, string purpose)
    {
        var name = $"{purpose}_coordination_{Guid.NewGuid():N}";
        await using var connection = new NpgsqlConnection(admin);
        await connection.OpenAsync();
        await using var create = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", connection);
        await create.ExecuteNonQueryAsync();
        return new NpgsqlConnectionStringBuilder(admin) { Database = name, Pooling = false }.ConnectionString;
    }

    public async ValueTask DisposeAsync()
    {
        if (host is not null)
        {
            await host.StopAsync();
            await host.DisposeAsync();
        }

        Member.Dispose();
        await core.DisposeAsync();
        await stub.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        await using var connection = new NpgsqlConnection(await DomusMind.Api.Tests.Languages.PostgreSqlServer.AdminConnectionStringAsync());
        await connection.OpenAsync();
        foreach (var name in databases)
        {
            await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)", connection);
            await drop.ExecuteNonQueryAsync();
        }
    }
}
