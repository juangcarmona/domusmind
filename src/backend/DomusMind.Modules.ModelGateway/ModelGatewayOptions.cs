using DomusMind.Modules.ModelGateway.Contracts;

namespace DomusMind.Modules.ModelGateway;

/// <summary>
/// Configuration section "Models" (ADR-0028 decision 2). The deployment lists OpenAI-compatible endpoints; DomusMind
/// records only each one's name, models and whether it is local or hosted. Keys come from the deployment, never the repository.
/// </summary>
internal sealed class ModelGatewayOptions
{
    public const string Section = "Models";

    /// <summary>Configured endpoints in order of preference. The first allowed one that lists the requested model answers.</summary>
    public List<ModelEndpointOptions> Endpoints { get; set; } = [];

    /// <summary>The deployment's local inference model for document assistance.</summary>
    public string ChatModel { get; set; } = string.Empty;

    /// <summary>The embedding model Knowledge asks for (ADR-0021 decision 3). A local endpoint must list it.</summary>
    public string EmbeddingModel { get; set; } = ILocalEmbeddings.DefaultModel;

    /// <summary>Longest wait for an upstream answer. There is no retry: a slow or failing endpoint is a visible outcome.</summary>
    public TimeSpan UpstreamTimeout { get; set; } = TimeSpan.FromSeconds(20);
}

internal enum EndpointKind
{
    /// <summary>Runs where the household controls it (a llama.cpp server, a gateway in front of local models).</summary>
    Local,

    /// <summary>A hosted provider. Selectable only after a manager chose it, which does not exist yet.</summary>
    Hosted,
}

internal sealed class ModelEndpointOptions
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Base URL of the OpenAI-compatible API including the version segment, for example <c>http://host:8080/v1</c>.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;

    public List<string> Models { get; set; } = [];

    public EndpointKind Kind { get; set; } = EndpointKind.Local;

    /// <summary>A development stub that answers without a model. Selectable only in the Development environment.</summary>
    public bool IsStub { get; set; }
}
