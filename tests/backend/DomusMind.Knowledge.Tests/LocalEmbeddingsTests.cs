using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using DomusMind.Modules.ModelGateway;
using DomusMind.Modules.ModelGateway.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace DomusMind.Knowledge.Tests;

/// <summary>Runs only when a real model endpoint is supplied; otherwise it is reported as Skipped.</summary>
public sealed class RealEmbeddingFactAttribute : FactAttribute
{
    public const string EndpointVariable = "DOMUSMIND_REAL_MODEL_ENDPOINT";

    public RealEmbeddingFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(System.Environment.GetEnvironmentVariable(EndpointVariable)))
            Skip = $"Set {EndpointVariable} (an OpenAI-compatible base URL ending in /v1) to run against a real embedding model.";
    }
}

/// <summary>The core's embedding endpoint (ADR-0021 decision 3, ADR-0028): local endpoints only, no fallback, no content logged.</summary>
public sealed class LocalEmbeddingsTests
{
    private sealed class Upstream(Func<HttpRequestMessage, string, HttpResponseMessage> answer) : HttpMessageHandler
    {
        public List<(Uri Uri, string Body)> Calls { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            Calls.Add((request.RequestUri!, body));
            return answer(request, body);
        }
    }

    private sealed class Environment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "tests";
        public string ContentRootPath { get; set; } = "/";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static ILocalEmbeddings Create(Upstream upstream, Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHostEnvironment>(new Environment("Production"));
        services.AddModelGatewayModule(configuration);
        services.AddHttpClient("model-gateway-upstream").ConfigurePrimaryHttpMessageHandler(() => upstream);
        return services.BuildServiceProvider().CreateScope().ServiceProvider.GetRequiredService<ILocalEmbeddings>();
    }

    private static Dictionary<string, string?> Endpoint(string kind = "Local", string models = "nomic-embed-text") => new()
    {
        ["ConnectionStrings:domusmind"] = "Host=unused",
        ["Models:EmbeddingModel"] = "nomic-embed-text",
        ["Models:Endpoints:0:Name"] = "local-embeddings",
        ["Models:Endpoints:0:BaseUrl"] = "http://models.invalid/v1",
        ["Models:Endpoints:0:Kind"] = kind,
        ["Models:Endpoints:0:Models:0"] = models,
    };

    private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static string Answer(params (int Index, float[] Vector)[] items) =>
        new JsonObject
        {
            ["data"] = new JsonArray(items.Select(i => (JsonNode)new JsonObject
            {
                ["index"] = i.Index, ["embedding"] = new JsonArray(i.Vector.Select(v => (JsonNode)JsonValue.Create(v)!).ToArray()),
            }).ToArray()),
        }.ToJsonString();

    [Fact]
    public async Task Inputs_go_to_the_local_endpoint_as_one_request_and_vectors_come_back_in_input_order()
    {
        var upstream = new Upstream((_, _) => Json(HttpStatusCode.OK, Answer((1, [0.2f, 0.2f]), (0, [0.1f, 0.1f]))));
        var embeddings = Create(upstream, Endpoint());

        var outcome = await embeddings.EmbedAsync(["first", "second"], CancellationToken.None);

        outcome.IsAvailable.Should().BeTrue();
        outcome.Vectors!.Select(v => v[0]).Should().Equal(0.1f, 0.2f);
        upstream.Calls.Should().ContainSingle();
        upstream.Calls[0].Uri.AbsoluteUri.Should().Be("http://models.invalid/v1/embeddings");
        var sent = JsonNode.Parse(upstream.Calls[0].Body)!;
        sent["model"]!.GetValue<string>().Should().Be("nomic-embed-text");
        sent["input"]!.AsArray().Select(n => n!.GetValue<string>()).Should().Equal("first", "second");
    }

    [Fact]
    public async Task A_hosted_endpoint_is_never_used_for_embeddings()
    {
        var upstream = new Upstream((_, _) => Json(HttpStatusCode.OK, Answer((0, [0.1f]))));
        var embeddings = Create(upstream, Endpoint(kind: "Hosted"));

        var outcome = await embeddings.EmbedAsync(["household text"], CancellationToken.None);

        outcome.IsAvailable.Should().BeFalse();
        upstream.Calls.Should().BeEmpty("document text never leaves the local models");
    }

    /// <summary>A selection that wrongly allows every configured endpoint, as a future change to the allow rule could.</summary>
    private sealed class HostedSelection : EndpointSelection
    {
        private readonly List<ModelEndpointOptions> endpoints;

        public HostedSelection(Microsoft.Extensions.Options.IOptions<ModelGatewayOptions> options, IHostEnvironment environment) : base(options, environment) =>
            endpoints = options.Value.Endpoints;

        public override ModelEndpointOptions? Select(string model) => endpoints.FirstOrDefault(e => e.Models.Contains(model));
    }

    [Fact]
    public async Task A_hosted_endpoint_is_refused_even_when_the_selection_returns_it()
    {
        var upstream = new Upstream((_, _) => Json(HttpStatusCode.OK, Answer((0, [0.1f]))));
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(Endpoint(kind: "Hosted")).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHostEnvironment>(new Environment("Production"));
        services.AddModelGatewayModule(configuration);
        services.AddScoped<EndpointSelection, HostedSelection>();
        services.AddHttpClient("model-gateway-upstream").ConfigurePrimaryHttpMessageHandler(() => upstream);
        var embeddings = services.BuildServiceProvider().CreateScope().ServiceProvider.GetRequiredService<ILocalEmbeddings>();

        var outcome = await embeddings.EmbedAsync(["household text"], CancellationToken.None);

        outcome.IsAvailable.Should().BeFalse();
        upstream.Calls.Should().BeEmpty("document text never leaves the local models");
    }

    [Fact]
    public async Task An_endpoint_that_does_not_list_the_embedding_model_is_not_used()
    {
        var upstream = new Upstream((_, _) => Json(HttpStatusCode.OK, Answer((0, [0.1f]))));
        var embeddings = Create(upstream, Endpoint(models: "some-chat-model"));

        (await embeddings.EmbedAsync(["household text"], CancellationToken.None)).IsAvailable.Should().BeFalse();
        upstream.Calls.Should().BeEmpty();
    }

    [Theory]
    [InlineData(500, "{}")]
    [InlineData(200, "not json")]
    [InlineData(200, "{\"data\":[]}")]
    public async Task A_failing_or_malformed_answer_is_unavailable(int status, string body)
    {
        var embeddings = Create(new Upstream((_, _) => Json((HttpStatusCode)status, body)), Endpoint());

        (await embeddings.EmbedAsync(["household text"], CancellationToken.None)).IsAvailable.Should().BeFalse();
    }

    [Fact]
    public async Task An_unreachable_endpoint_is_unavailable()
    {
        var embeddings = Create(new Upstream((_, _) => throw new HttpRequestException("connection refused")), Endpoint());

        (await embeddings.EmbedAsync(["household text"], CancellationToken.None)).IsAvailable.Should().BeFalse();
    }

    /// <summary>
    /// Gated on DOMUSMIND_REAL_MODEL_ENDPOINT (an OpenAI-compatible base URL including /v1, for example a local llama.cpp
    /// server running an embedding model). DOMUSMIND_REAL_EMBEDDING_MODEL names the model (default nomic-embed-text).
    /// Without the variable the test is reported as Skipped.
    /// </summary>
    [RealEmbeddingFact]
    public async Task A_real_local_model_returns_vectors_of_the_stored_dimension()
    {
        var endpoint = System.Environment.GetEnvironmentVariable(RealEmbeddingFactAttribute.EndpointVariable)!;
        var model = System.Environment.GetEnvironmentVariable("DOMUSMIND_REAL_EMBEDDING_MODEL") ?? "nomic-embed-text";
        var apiKey = System.Environment.GetEnvironmentVariable("DOMUSMIND_REAL_MODEL_API_KEY") ?? string.Empty;
        var dimensions = System.Environment.GetEnvironmentVariable("DOMUSMIND_REAL_EMBEDDING_DIMENSIONS") is { } configured
            ? int.Parse(configured, System.Globalization.CultureInfo.InvariantCulture)
            : DomusMind.Modules.Knowledge.KnowledgeOptions.DefaultEmbeddingDimensions;
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:domusmind"] = "Host=unused",
            ["Models:EmbeddingModel"] = model,
            ["Models:UpstreamTimeout"] = "00:01:00",
            ["Models:Endpoints:0:Name"] = "real-local",
            ["Models:Endpoints:0:BaseUrl"] = endpoint,
            ["Models:Endpoints:0:ApiKey"] = apiKey,
            ["Models:Endpoints:0:Kind"] = "Local",
            ["Models:Endpoints:0:Models:0"] = model,
        };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHostEnvironment>(new Environment("Production"));
        services.AddModelGatewayModule(configuration);
        var embeddings = services.BuildServiceProvider().CreateScope().ServiceProvider.GetRequiredService<ILocalEmbeddings>();

        var outcome = await embeddings.EmbedAsync(["The boiler service contract renews every March."], CancellationToken.None);

        outcome.IsAvailable.Should().BeTrue();
        outcome.Vectors!.Single().Length.Should().Be(dimensions);
    }
}
