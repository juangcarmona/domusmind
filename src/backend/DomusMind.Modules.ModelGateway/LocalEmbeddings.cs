using System.Text.Json;
using System.Text.Json.Nodes;
using DomusMind.Modules.ModelGateway.Contracts;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.ModelGateway;

/// <summary>
/// Embeddings through the endpoint selection of ADR-0028: only a local endpoint that lists the configured embedding model
/// answers, and when none qualifies or the call fails the outcome is unavailable. There is no fallback and the input text is
/// never logged. The call is not recorded in <c>models.model_calls</c> yet because that table is keyed by work item (gap in the #448 evidence).
/// </summary>
internal sealed class LocalEmbeddings(EndpointSelection selection, UpstreamModelClient upstream, IOptions<ModelGatewayOptions> options) : ILocalEmbeddings
{
    public async Task<EmbeddingOutcome> EmbedAsync(IReadOnlyList<string> inputs, CancellationToken cancellationToken)
    {
        if (inputs.Count == 0) return new EmbeddingOutcome([]);

        var model = options.Value.EmbeddingModel;
        if (selection.Select(model) is not { } endpoint) return EmbeddingOutcome.Unavailable;

        var request = new JsonObject
        {
            ["model"] = model,
            ["input"] = new JsonArray(inputs.Select(i => (JsonNode)JsonValue.Create(i)!).ToArray()),
        };
        var result = await upstream.EmbedAsync(endpoint, request, cancellationToken);
        return result.Outcome == UpstreamOutcome.Answered && Parse(result.Body, inputs.Count) is { } vectors
            ? new EmbeddingOutcome(vectors)
            : EmbeddingOutcome.Unavailable;
    }

    private static float[][]? Parse(string? body, int expected)
    {
        try
        {
            if (JsonNode.Parse(body ?? string.Empty)?["data"] is not JsonArray data || data.Count != expected) return null;
            var vectors = new float[expected][];
            foreach (var item in data)
            {
                var index = item?["index"]?.GetValue<int>() ?? -1;
                if (index < 0 || index >= expected || vectors[index] is not null) return null;
                if (item?["embedding"] is not JsonArray embedding || embedding.Count == 0) return null;
                vectors[index] = embedding.Select(n => n!.GetValue<float>()).ToArray();
            }

            return vectors;
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }
}
