using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Knowledge.Indexing;

/// <summary>
/// Wraps the embedding generator and fails closed: any error, a wrong count or a wrong dimension is "unavailable" (null),
/// never a partial answer. Search turns null into a meaning-unavailable result and the indexer into a retryable failure.
/// </summary>
internal sealed class PassageEmbedder(
    IEmbeddingGenerator<string, Embedding<float>> generator, IOptions<KnowledgeOptions>? options = null)
{
    private const int BatchSize = 32;
    private readonly int _dimensions = options?.Value.EmbeddingDimensions ?? KnowledgeOptions.DefaultEmbeddingDimensions;

    public string Profile { get; } = (options?.Value ?? new KnowledgeOptions()).EmbeddingProfile;

    public async Task<float[][]?> EmbedAsync(IReadOnlyList<string> inputs, CancellationToken cancellationToken)
    {
        var vectors = new List<float[]>(inputs.Count);
        try
        {
            foreach (var batch in inputs.Chunk(BatchSize))
            {
                var result = await generator.GenerateAsync(batch, cancellationToken: cancellationToken);
                if (result.Count != batch.Length) return null;
                vectors.AddRange(result.Select(e => e.Vector.ToArray()));
            }

            return vectors.All(v => v.Length == _dimensions) ? [.. vectors] : null;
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
