using Microsoft.Extensions.AI;

namespace DomusMind.Modules.Knowledge.Indexing;

/// <summary>
/// Wraps the embedding generator and fails closed: any error, a wrong count or a wrong dimension is "unavailable" (null),
/// never a partial answer. Search turns null into a meaning-unavailable result and the indexer into a retryable failure.
/// </summary>
internal sealed class PassageEmbedder(IEmbeddingGenerator<string, Embedding<float>> generator)
{
    public async Task<float[][]?> EmbedAsync(IReadOnlyList<string> inputs, CancellationToken cancellationToken)
    {
        if (inputs.Count == 0) return [];
        try
        {
            var result = await generator.GenerateAsync(inputs, cancellationToken: cancellationToken);
            if (result.Count != inputs.Count) return null;
            var vectors = result.Select(e => e.Vector.ToArray()).ToArray();
            return vectors.All(v => v.Length == Infrastructure.KnowledgeDbContext.EmbeddingDimensions) ? vectors : null;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
