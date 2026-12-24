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
        Task<bool>? work = null;
        try
        {
            work = Task.Run(() => ExtractAndIndexAsync(job, bound.Token), CancellationToken.None);
            var found = await work.WaitAsync(limit, cancellationToken);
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
            await LetAbandonedWorkEndAsync(work);
        }
        catch (ContentTooLargeException)
        {
            await queue.FailAsync(job, "content_too_large", false, cancellationToken);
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

    /// <summary>
    /// A time limit cannot stop code that does not look at its token. The slot stays held until the abandoned extraction has actually
    /// ended, so the next document never starts while it still uses CPU and memory (ADR-0021 decision 8: one document at a time). Its
    /// token is already cancelled, so it cannot write, and its own outcome is dropped.
    /// </summary>
    private static async Task LetAbandonedWorkEndAsync(Task<bool>? work)
    {
        if (work is null) return;
        try
        {
            await work;
        }
        catch (Exception)
        {
            // The job already failed with the timeout code; whatever the abandoned run ended with is of no interest.
        }
    }

    /// <summary>Returns false when the owning module no longer has the content.</summary>
    private async Task<bool> ExtractAndIndexAsync(IndexJob job, CancellationToken token)
    {
        var source = contents.FirstOrDefault(c => string.Equals(c.OwningModule, job.OwningModule, StringComparison.Ordinal));
        if (source is null) return false;
        await using var opened = await source.OpenAsync(job.SourceId, job.Version, token);
        if (opened is null) return false;
        await using var stream = await BoundedAsync(opened, options.Value.MaxContentBytes, token);

        var document = extractor.Extract(stream, token);
        var passages = chunker.Chunk(document);
        token.ThrowIfCancellationRequested(); // a run that outlived its limit must not write
        await indexer.IndexAsync(job.OwningModule, job.SourceId, job.Version, passages, token);
        return true;
    }

    /// <summary>Refuses content above the size cap before extraction. A stream that cannot report its length is read up to the cap only.</summary>
    private static async Task<Stream> BoundedAsync(Stream content, long maxBytes, CancellationToken token)
    {
        if (content.CanSeek)
        {
            if (content.Length > maxBytes) throw new ContentTooLargeException();
            return content;
        }

        var copy = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await content.ReadAsync(buffer, token)) > 0)
        {
            if (copy.Length + read > maxBytes) throw new ContentTooLargeException();
            copy.Write(buffer, 0, read);
        }

        copy.Position = 0;
        return copy;
    }
}

/// <summary>The content is larger than <see cref="KnowledgeOptions.MaxContentBytes"/>. The work fails without retry.</summary>
internal sealed class ContentTooLargeException : Exception;
