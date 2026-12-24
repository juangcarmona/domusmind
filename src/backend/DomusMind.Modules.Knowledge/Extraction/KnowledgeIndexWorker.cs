using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Indexing;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Knowledge.Extraction;

/// <summary>One unit of queued indexing work: an exact source version to extract and index.</summary>
internal sealed record IndexJob(Guid Id, string OwningModule, string SourceId, string Version, int Attempt);

/// <summary>The queue the worker drains. The platform queue (ADR-0018) is the production implementation (gap: not wired yet).</summary>
internal interface IIndexJobQueue
{
    Task<IndexJob?> ClaimAsync(CancellationToken cancellationToken);

    Task CompleteAsync(IndexJob job, CancellationToken cancellationToken);

    Task FailAsync(IndexJob job, string code, bool retryable, CancellationToken cancellationToken);
}

/// <summary>
/// The queue until the platform-queue adapter exists (recorded gap): it never has work. It exists so the worker can be built, which the
/// host checks at start in Development; <see cref="KnowledgeIndexHostedService"/> recognises it and does not poll.
/// </summary>
internal sealed class UnwiredIndexJobQueue : IIndexJobQueue
{
    public Task<IndexJob?> ClaimAsync(CancellationToken cancellationToken) => Task.FromResult<IndexJob?>(null);

    public Task CompleteAsync(IndexJob job, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task FailAsync(IndexJob job, string code, bool retryable, CancellationToken cancellationToken) => Task.CompletedTask;
}

/// <summary>
/// Extracts and indexes one queued document at a time, within a time limit (ADR-0021 decision 8). A document that exceeds the
/// limit fails with a retryable outcome and the caller moves on to the next one. Failure codes name the cause and never carry
/// document text.
/// </summary>
internal sealed class KnowledgeIndexWorker(
    IIndexJobQueue queue,
    IEnumerable<IDocumentContentSource> contents,
    IDocumentTextExtractor extractor,
    IPassageChunker chunker,
    PassageIndexer indexer,
    IOptions<KnowledgeOptions> options)
{
    public const string TimeoutCode = "extraction_timeout";
    private readonly SemaphoreSlim one = new(1, 1);

    /// <summary>Takes at most one job. Returns false when the queue was empty.</summary>
    public async Task<bool> RunOnceAsync(CancellationToken cancellationToken)
    {
        await one.WaitAsync(cancellationToken);
        try
        {
            if (await queue.ClaimAsync(cancellationToken) is not { } job) return false;
            await ProcessAsync(job, cancellationToken);
            return true;
        }
        finally
        {
            one.Release();
        }
    }

    private async Task ProcessAsync(IndexJob job, CancellationToken cancellationToken)
    {
        var limit = options.Value.ExtractionTimeLimit;
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        bound.CancelAfter(limit);
        try
        {
            var found = await Task.Run(() => ExtractAndIndexAsync(job, bound.Token), bound.Token).WaitAsync(limit, cancellationToken);
            if (found) await queue.CompleteAsync(job, cancellationToken);
            else await queue.FailAsync(job, "content_unavailable", false, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is TimeoutException or OperationCanceledException)
        {
            await bound.CancelAsync();
            await queue.FailAsync(job, TimeoutCode, true, cancellationToken);
        }
        catch (EmbeddingUnavailableException)
        {
            await queue.FailAsync(job, "embedding_unavailable", true, cancellationToken);
        }
        catch (DocumentExtractionException)
        {
            await queue.FailAsync(job, "extraction_failed", false, cancellationToken);
        }
        catch (SourceNotPublishableException)
        {
            await queue.FailAsync(job, "source_not_publishable", false, cancellationToken);
        }
        catch (Exception)
        {
            await queue.FailAsync(job, "indexing_failed", true, cancellationToken);
        }
    }

    /// <summary>Returns false when the owning module no longer has the content.</summary>
    private async Task<bool> ExtractAndIndexAsync(IndexJob job, CancellationToken token)
    {
        var source = contents.FirstOrDefault(c => string.Equals(c.OwningModule, job.OwningModule, StringComparison.Ordinal));
        if (source is null) return false;
        await using var stream = await source.OpenAsync(job.SourceId, job.Version, token);
        if (stream is null) return false;

        var document = extractor.Extract(stream, token);
        var passages = chunker.Chunk(document);
        token.ThrowIfCancellationRequested(); // a run that outlived its limit must not write
        await indexer.IndexAsync(job.OwningModule, job.SourceId, job.Version, passages, token);
        return true;
    }
}
