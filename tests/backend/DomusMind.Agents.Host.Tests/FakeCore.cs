using System.Net;
using System.Text;
using DomusMind.Agents.Contracts;
using DomusMind.Agents.Host.Core;
using DomusMind.Agents.Host.Running;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace DomusMind.Agents.Host.Tests;

internal sealed record RecordedCall(HttpMethod Method, string Path, string Query, string? Bearer, string Body, IReadOnlyList<string> Headers);

/// <summary>A core that answers by a function and records every call, so a test sees exactly what a tool sent.</summary>
internal sealed class FakeCore : HttpMessageHandler, IHttpClientFactory
{
    private readonly Func<RecordedCall, HttpResponseMessage> respond;
    private readonly object gate = new();
    private readonly List<RecordedCall> calls = [];

    public FakeCore(Func<RecordedCall, HttpResponseMessage> respond) => this.respond = respond;

    public IReadOnlyList<RecordedCall> Calls
    {
        get
        {
            lock (gate) return [.. calls];
        }
    }

    public HttpClient CreateClient(string name) => new(this, disposeHandler: false) { BaseAddress = new Uri("http://core.test/") };

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        var call = new RecordedCall(
            request.Method, request.RequestUri!.AbsolutePath, request.RequestUri.Query, request.Headers.Authorization?.Parameter, body,
            [.. request.Headers.Select(h => h.Key)]);
        lock (gate) calls.Add(call);
        return respond(call);
    }

    public static HttpResponseMessage Json(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    public CoreClient Client(AgentsHostOptions options) =>
        new(this, Options.Create(new CoreConnectionOptions { BaseUrl = "http://core.test", ClientId = "host", ClientSecret = "secret" }), Options.Create(options));
}

/// <summary>A claim and the tool set built from it, the way the runner builds them.</summary>
internal sealed class ToolFixture
{
    public static readonly Guid ItemId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    public const string WorkToken = "work-token-for-the-tool-tests";

    public ToolFixture(FakeCore core, string agent, string[] allowed, TimeSpan? deadlineIn = null, Action<AgentsHostOptions>? configure = null)
    {
        Options = new AgentsHostOptions
        {
            SpecialistPollInterval = TimeSpan.FromMilliseconds(40),
            SpecialistWaitReserve = TimeSpan.FromMilliseconds(400),
        };
        configure?.Invoke(Options);
        Claim = new ClaimWorkResponse(
            new WorkItemDto(ItemId, "agent-request", agent, "{\"text\":\"x\"}", 1, 1, 2, DateTimeOffset.UtcNow + (deadlineIn ?? TimeSpan.FromSeconds(30))),
            WorkToken, DateTimeOffset.UtcNow.AddSeconds(30), allowed);
        Run = new CancellationTokenSource();
        State = new RunState(Run);
        Functions = ToolSet.Build(Claim, core.Client(Options), Options, State);
    }

    public AgentsHostOptions Options { get; }
    public ClaimWorkResponse Claim { get; }
    public CancellationTokenSource Run { get; }
    public RunState State { get; }
    public IReadOnlyList<AIFunction> Functions { get; }

    public AIFunction Tool(string name) => Functions.Single(f => f.Name == name);

    public async Task<string> InvokeAsync(string name, params (string Name, object? Value)[] arguments)
    {
        var args = new AIFunctionArguments();
        foreach (var (key, value) in arguments) args[key] = value;
        return (await Tool(name).InvokeAsync(args))?.ToString() ?? string.Empty;
    }
}
