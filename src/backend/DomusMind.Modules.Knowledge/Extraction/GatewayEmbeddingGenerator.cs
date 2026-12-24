using DomusMind.Modules.ModelGateway.Contracts;
using Microsoft.Extensions.AI;

namespace DomusMind.Modules.Knowledge.Extraction;

/// <summary>
/// The <see cref="IEmbeddingGenerator{TInput, TEmbedding}"/> of the module (ADR-0021 decision 3): it asks the core's local
/// embedding endpoint (ADR-0028), the only caller of models, and never talks to a model itself.
/// </summary>
internal sealed class GatewayEmbeddingGenerator(ILocalEmbeddings embeddings) : IEmbeddingGenerator<string, Embedding<float>>
{
    public async Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
        IEnumerable<string> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default)
    {
        var outcome = await embeddings.EmbedAsync(values.ToList(), cancellationToken);
        if (outcome.Vectors is not { } vectors) throw new InvalidOperationException("The local embedding model did not answer.");
        return new GeneratedEmbeddings<Embedding<float>>(vectors.Select(v => new Embedding<float>(v)));
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}
