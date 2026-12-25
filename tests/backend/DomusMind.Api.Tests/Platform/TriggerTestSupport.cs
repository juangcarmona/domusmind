using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DomusMind.Api.Tests.Platform;

/// <summary>Calls the trigger routes as the operator and reads the stored rows, so tests state outcomes, not implementation.</summary>
internal static class TriggerTestSupport
{
    public const string Job = "source-change-summary";
    public const string Zone = "Europe/Madrid";

    public static object NewTrigger(string at = "09:00", string zone = Zone, string job = Job, string? recordId = null) =>
        new { job, sourceModule = "agenda", sourceRecordId = recordId ?? AgentApiHost.Household.ToString(), atLocal = at, timeZoneId = zone };

    public static async Task<JsonElement> SendAsync(this AgentApiHost host, HttpMethod method, string uri, Guid user, object? body = null)
    {
        var response = await host.Client.SendAsync(host.AsOperator(method, uri, user, body));
        var text = await response.Content.ReadAsStringAsync();
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone();
    }

    public static async Task<HttpResponseMessage> PostAsync(this AgentApiHost host, string uri, Guid user, object? body = null) =>
        await host.Client.SendAsync(host.AsOperator(HttpMethod.Post, uri, user, body));

    public static async Task<Guid> CreateAsync(this AgentApiHost host, Guid user, object? body = null)
    {
        var response = await host.Client.SendAsync(host.AsOperator(HttpMethod.Post, "/api/platform/triggers", user, body ?? NewTrigger()));
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("id").GetGuid();
    }

    public static async Task<JsonElement> GetTriggerAsync(this AgentApiHost host, Guid user, Guid id)
    {
        var list = await host.SendAsync(HttpMethod.Get, "/api/platform/triggers", user);
        return list.EnumerateArray().Single(t => t.GetProperty("id").GetGuid() == id);
    }

    public static async Task<long> CountAsync(AgentApiDatabase database, string sql)
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }
}

/// <summary>A household source with a version the test controls. It counts reads so a test can prove a source was never touched.</summary>
internal sealed class FakeJobSource : DomusMind.Modules.Platform.Contracts.IJobSource
{
    private int reads;

    public string Module => "agenda";

    public int Reads => Volatile.Read(ref reads);

    public DomusMind.Modules.Platform.Contracts.JobSourceReading Reading { get; set; } =
        new(DomusMind.Modules.Platform.Contracts.JobSourceStatus.Available, "v1", "2027-01-18 10:00 Dentist for the children");

    public Exception? Failure { get; set; }

    /// <summary>Runs while the source is being read, so a test can change something at that moment.</summary>
    public Func<Task>? DuringRead { get; set; }

    public async Task<DomusMind.Modules.Platform.Contracts.JobSourceReading> ReadAsync(Guid householdId, string recordId, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref reads);
        if (DuringRead is { } during) await during();
        return Failure is null ? Reading : throw Failure;
    }
}

/// <summary>Runs one scheduler pass the way the hosted service does, in its own scope.</summary>
internal static class TriggerEngineDriver
{
    public static async Task TickAsync(this AgentApiHost host)
    {
        using var scope = host.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DomusMind.Modules.Platform.Triggers.TriggerEngine>().TickAsync(CancellationToken.None);
    }

    public static async Task<List<JsonElement>> OccurrencesAsync(this AgentApiHost host, Guid user, Guid trigger)
    {
        var list = await host.SendAsync(HttpMethod.Get, $"/api/platform/triggers/{trigger}/occurrences", user);
        return [.. list.EnumerateArray()];
    }

    /// <summary>Claims the next work item as the agents host and completes it with an answer. Returns the claim.</summary>
    public static async Task<DomusMind.Agents.Contracts.ClaimWorkResponse?> AnswerNextAsync(this AgentApiHost host, string answer)
    {
        var claim = await host.ClaimAsync();
        if (claim is null) return null;
        var done = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{claim.Item.Id}/complete", claim.WorkToken,
            new DomusMind.Agents.Contracts.CompleteWorkRequest(answer)));
        done.EnsureSuccessStatusCode();
        return claim;
    }

    /// <summary>Starts a host with a fake clock at <paramref name="now"/> and the given source. Ticks happen only when the test asks, unless <paramref name="hostedTick"/> is set.</summary>
    public static async Task<AgentApiHost> StartTriggerHostAsync(
        AgentApiDatabase database, FakeJobSource source, DateTimeOffset now, bool hostedTick = false, string runDeadline = "00:10:00",
        Action<IServiceCollection>? configure = null)
    {
        var host = await AgentApiHost.StartAsync(database, fakeClock: true,
            settings: new()
            {
                ["Platform:Triggers:TickInterval"] = hostedTick ? "00:00:00.100" : "30.00:00:00",
                ["Platform:Triggers:RunDeadline"] = runDeadline,
            },
            configureServices: services =>
            {
                services.AddSingleton<DomusMind.Modules.Platform.Contracts.IJobSource>(source);
                configure?.Invoke(services);
            });
        host.Clock!.SetUtcNow(now);
        return host;
    }

    /// <summary>A trigger with both the source and the execution grant, enabled at the current fake time.</summary>
    public static async Task<Guid> ReadyTriggerAsync(this AgentApiHost host, Guid user, string at = "09:00", string zone = TriggerTestSupport.Zone)
    {
        var id = await host.CreateAsync(user, TriggerTestSupport.NewTrigger(at, zone));
        await host.PostAsync($"/api/platform/triggers/{id}/grants", user, new { source = true, execution = true });
        (await host.PostAsync($"/api/platform/triggers/{id}/enable", user)).EnsureSuccessStatusCode();
        return id;
    }
}

/// <summary>A delivery channel the test controls. It counts sends and answers checks as scripted.</summary>
internal sealed class FakeSink : DomusMind.Modules.Platform.Contracts.IPublicationSink
{
    private int sends;

    public int Sends => Volatile.Read(ref sends);

    public string? LastText { get; private set; }

    public DomusMind.Modules.Platform.Contracts.PublicationAudience? LastAudience { get; private set; }

    public DomusMind.Modules.Platform.Contracts.DeliveryReport Next { get; set; } = new(DomusMind.Modules.Platform.Contracts.DeliveryOutcome.Delivered);

    public DomusMind.Modules.Platform.Contracts.DeliveryCheck Check { get; set; } = DomusMind.Modules.Platform.Contracts.DeliveryCheck.Unknown;

    public async Task<DomusMind.Modules.Platform.Contracts.DeliveryReport> SendAsync(Guid householdId, string deliveryKey, string text, DomusMind.Modules.Platform.Contracts.PublicationAudience audience, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref sends);
        LastText = text;
        LastAudience = audience;
        await Task.Delay(30, cancellationToken);
        return Next;
    }

    public Task<DomusMind.Modules.Platform.Contracts.DeliveryCheck> CheckAsync(Guid householdId, string deliveryKey, DomusMind.Modules.Platform.Contracts.PublicationAudience audience, CancellationToken cancellationToken) =>
        Task.FromResult(Check);
}
