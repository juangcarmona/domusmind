using System.Net;
using System.Net.Http.Json;
using System.Text;
using DomusMind.Agents.Contracts;
using DomusMind.Api.Tests.Platform;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DomusMind.Api.Tests.ModelGateway;

/// <summary>An in-process stand-in for a model endpoint. It records what the core sent and answers as each test says.</summary>
internal sealed class FakeUpstream(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
{
    private readonly List<Received> calls = [];

    public IReadOnlyList<Received> Calls { get { lock (calls) return calls.ToArray(); } }

    internal sealed record Received(Uri Uri, string? Authorization, string Body);

    public static FakeUpstream Answering(string content = "A short reply.", string model = "model-a") =>
        new((_, _) => Task.FromResult(Json(HttpStatusCode.OK, ChatAnswer(content, model))));

    public static string ChatAnswer(string content, string model) =>
        $$$"""
        {"id":"chatcmpl-1","object":"chat.completion","created":1,"model":"{{{model}}}",
         "choices":[{"index":0,"message":{"role":"assistant","content":"{{{content}}}"},"finish_reason":"stop"}],
         "usage":{"prompt_tokens":7,"completion_tokens":3,"total_tokens":10}}
        """;

    public static HttpResponseMessage Json(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        lock (calls) calls.Add(new Received(request.RequestUri!, request.Headers.Authorization?.ToString(), body));
        return await respond(request, cancellationToken);
    }
}

/// <summary>Configuration of one model endpoint, written as the Models:Endpoints section.</summary>
internal sealed record EndpointSetting(
    string Name,
    string BaseUrl,
    string[] Models,
    string Kind = "Local",
    bool IsStub = false,
    string ApiKey = "upstream-key")
{
    public static Dictionary<string, string?> Section(IReadOnlyList<EndpointSetting> endpoints, string? timeout = null)
    {
        var settings = new Dictionary<string, string?>();
        for (var i = 0; i < endpoints.Count; i++)
        {
            var e = endpoints[i];
            var prefix = $"Models:Endpoints:{i}";
            settings[$"{prefix}:Name"] = e.Name;
            settings[$"{prefix}:BaseUrl"] = e.BaseUrl;
            settings[$"{prefix}:ApiKey"] = e.ApiKey;
            settings[$"{prefix}:Kind"] = e.Kind;
            settings[$"{prefix}:IsStub"] = e.IsStub ? "true" : "false";
            for (var m = 0; m < e.Models.Length; m++) settings[$"{prefix}:Models:{m}"] = e.Models[m];
        }

        if (timeout is not null) settings["Models:UpstreamTimeout"] = timeout;
        return settings;
    }
}

internal static class GatewayHost
{
    public const string ChatPath = "/v1/chat/completions";

    public static Task<AgentApiHost> StartAsync(
        AgentApiDatabase database,
        HttpMessageHandler upstream,
        IReadOnlyList<EndpointSetting> endpoints,
        string? timeout = null,
        string environment = "Production") =>
        AgentApiHost.StartAsync(
            database,
            settings: EndpointSetting.Section(endpoints, timeout),
            gateway: true,
            environment: environment,
            configureServices: services => services.ConfigureHttpClientDefaults(b => b.ConfigurePrimaryHttpMessageHandler(() => upstream)));

    /// <summary>Queues a request as a member and claims it as the host; returns the work token and the item id.</summary>
    public static async Task<(string Token, Guid Item)> ClaimedWorkAsync(AgentApiHost host)
    {
        await host.PostRequestAsync(AgentApiHost.Alice, "Plan the week");
        var claimed = (await host.ClaimAsync())!;
        return (claimed.WorkToken, claimed.Item.Id);
    }

    public static HttpRequestMessage Chat(AgentApiHost host, string token, string content = "Hello there", string model = "model-a", string extra = "")
    {
        var request = host.WithBearer(HttpMethod.Post, ChatPath, token);
        request.Content = new StringContent(
            $$"""{"model":"{{model}}","messages":[{"role":"user","content":"{{content}}"}]{{extra}}}""",
            Encoding.UTF8, "application/json");
        return request;
    }

    public static async Task<List<Dictionary<string, object?>>> ModelCallsAsync(AgentApiDatabase database)
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT * FROM models.model_calls ORDER BY created_at", connection);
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

    public static async Task<string> ErrorCodeAsync(HttpResponseMessage response)
    {
        using var json = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("error").GetProperty("code").GetString()!;
    }
}
