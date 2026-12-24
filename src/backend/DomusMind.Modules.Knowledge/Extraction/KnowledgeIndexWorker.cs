using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Indexing;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Knowledge.Extraction;

/// <summary>One unit of queued indexing work: an exact source version to extract and index.</summary>
internal sealed record IndexJob(Guid Id, string OwningModule, string SourceId, string Version, int Attempt);

/// <summary>The queue the worker drains. The platform queue (ADR-0018) is the production implementation.</summary>
internal interface IIndexJobQueue
{
    Task<IndexJob?> ClaimAsync(CancellationToken cancellationToken);

    Task CompleteAsync(IndexJob job, CancellationToken cancellationToken);

    Task FailAsync(IndexJob job, string code, bool retryable, CancellationToken cancellationToken);
}

internal sealed class KnowledgeIndexWorker(
    IIndexJobQueue queue,
    IEnumerable<IDocumentContentSource> contents,
    IDocumentTextExtractor extractor,
    IPassageChunker chunker,
    PassageIndexer indexer,
    IOptions<KnowledgeOptions> options)
{
    public Task<bool> RunOnceAsync(CancellationToken cancellationToken)
    {
        GC.KeepAlive((queue, contents, extractor, chunker, indexer, options));
        throw new NotImplementedException();
    }
}
