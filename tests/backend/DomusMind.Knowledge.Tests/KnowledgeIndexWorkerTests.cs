using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Extraction;
using DomusMind.Modules.Knowledge.Indexing;
using Microsoft.EntityFrameworkCore;
using DomusMind.Modules.Knowledge;
using Microsoft.Extensions.Options;

namespace DomusMind.Knowledge.Tests;

/// <summary>Extraction is bounded background work: one document at a time, with a time limit (BR-HOUSEHOLD-CONTENT-PROCESSING).</summary>
[Collection(ServerCollection.Name)]
public sealed class KnowledgeIndexWorkerTests(TestServer server)
{
    private sealed class FakeQueue(params IndexJob[] jobs) : IIndexJobQueue
    {
        private readonly Queue<IndexJob> pending = new(jobs);
        public List<IndexJob> Completed { get; } = [];
        public List<(IndexJob Job, string Code, bool Retryable)> Failed { get; } = [];
        public int Remaining => pending.Count;

        public Task<IndexJob?> ClaimAsync(CancellationToken cancellationToken)
        {
            lock (pending) return Task.FromResult(pending.Count == 0 ? null : pending.Dequeue());
        }

        public Task CompleteAsync(IndexJob job, CancellationToken cancellationToken)
        {
            lock (Completed) Completed.Add(job);
            return Task.CompletedTask;
        }

        public Task FailAsync(IndexJob job, string code, bool retryable, CancellationToken cancellationToken)
        {
            lock (Failed) Failed.Add((job, code, retryable));
            return Task.CompletedTask;
        }
    }

    private sealed class FakeContent(Func<string, Stream?> open) : IDocumentContentSource
    {
        public string OwningModule => "documents";

        public Task<Stream?> OpenAsync(string sourceId, string version, CancellationToken cancellationToken) => Task.FromResult(open(sourceId));
    }

    private sealed class FakeExtractor(Func<Stream, CancellationToken, ExtractedDocument> extract) : IDocumentTextExtractor
    {
        private int running;
        public int MaxConcurrent { get; private set; }

        public ExtractedDocument Extract(Stream content, CancellationToken cancellationToken)
        {
            var now = Interlocked.Increment(ref running);
            lock (this) MaxConcurrent = Math.Max(MaxConcurrent, now);
            try { return extract(content, cancellationToken); }
            finally { Interlocked.Decrement(ref running); }
        }
    }

    private static IndexJob Job(string sourceId) => new(Guid.NewGuid(), "documents", sourceId, "v1", 1);

    private static ExtractedDocument Text(string text) => new([new ExtractedSection("page 1", text)]);

    private static Stream Bytes() => new MemoryStream([1, 2, 3]);

    private async Task<(KnowledgeIndexWorker Worker, FakeQueue Queue, DomusMind.Modules.Knowledge.Infrastructure.KnowledgeDbContext Db, FakeEmbeddingGenerator Embeddings)> ArrangeAsync(
        IDocumentTextExtractor extractor, Func<string, Stream?>? content = null, TimeSpan? limit = null, long maxBytes = 1024 * 1024,
        KnowledgeOptions? configured = null, params IndexJob[] jobs)
    {
        var db = await Seed.MigratedAsync(server);
        var embeddings = new FakeEmbeddingGenerator();
        var queue = new FakeQueue(jobs);
        var worker = new KnowledgeIndexWorker(
            queue, [new FakeContent(content ?? (_ => Bytes()))], extractor, new PassageChunker(),
            new PassageIndexer(db, new PassageEmbedder(embeddings), TimeProvider.System, new OpenGate()),
            Options.Create(configured ?? new KnowledgeOptions { ExtractionTimeLimit = limit ?? TimeSpan.FromSeconds(10), MaxContentBytes = maxBytes }));
        return (worker, queue, db, embeddings);
    }

    [Fact]
    public async Task An_empty_queue_does_nothing()
    {
        var (worker, queue, db, _) = await ArrangeAsync(new FakeExtractor((_, _) => Text("unused")));
        await using var _ = db;

        (await worker.RunOnceAsync(CancellationToken.None)).Should().BeFalse();
        queue.Completed.Should().BeEmpty();
    }

    [Fact]
    public async Task A_job_is_extracted_chunked_indexed_and_completed()
    {
        var job = Job("boiler-contract");
        var (worker, queue, db, _) = await ArrangeAsync(new FakeExtractor((_, _) => Text("The boiler contract renews in March.")), jobs: job);
        await using var _ = db;

        (await worker.RunOnceAsync(CancellationToken.None)).Should().BeTrue();

        queue.Completed.Should().ContainSingle().Which.Should().Be(job);
        (await db.Passages.AsNoTracking().SingleAsync()).Text.Should().Be("The boiler contract renews in March.");
        (await db.Sources.AsNoTracking().SingleAsync()).CurrentVersion.Should().Be("v1");
    }

    [Fact]
    public async Task One_call_takes_one_job()
    {
        var (worker, queue, db, _) = await ArrangeAsync(new FakeExtractor((_, _) => Text("Some text.")), jobs: [Job("a"), Job("b")]);
        await using var _ = db;

        await worker.RunOnceAsync(CancellationToken.None);

        queue.Completed.Should().HaveCount(1);
        queue.Remaining.Should().Be(1);
    }

    [Fact]
    public async Task Concurrent_callers_never_extract_two_documents_at_once()
    {
        var extractor = new FakeExtractor((_, _) => { Thread.Sleep(100); return Text("Some text."); });
        var (worker, queue, db, _) = await ArrangeAsync(extractor, jobs: [Job("a"), Job("b"), Job("c")]);
        await using var _ = db;

        await Task.WhenAll(worker.RunOnceAsync(CancellationToken.None), worker.RunOnceAsync(CancellationToken.None), worker.RunOnceAsync(CancellationToken.None));

        queue.Completed.Should().HaveCount(3);
        extractor.MaxConcurrent.Should().Be(1);
    }

    [Fact]
    public async Task A_slow_document_fails_with_a_retryable_outcome_and_the_next_one_is_processed()
    {
        var extractor = new FakeExtractor((stream, token) =>
        {
            if (stream is MemoryStream { Length: 3 } && Interlocked.Increment(ref slowCalls) == 1)
            {
                Thread.Sleep(2000); // ignores the token on purpose: the limit must hold anyway
            }

            return Text("Fast text.");
        });
        slowCalls = 0;
        var slow = Job("slow");
        var fast = Job("fast");
        var limits = new KnowledgeOptions { ExtractionTimeLimit = TimeSpan.FromMilliseconds(250), MaxContentBytes = 1024 * 1024 };
        var (worker, queue, db, _) = await ArrangeAsync(extractor, configured: limits, jobs: [slow, fast]);
        await using var _ = db;

        await worker.RunOnceAsync(CancellationToken.None);
        // The short budget provokes abandonment; recovery is not a 250 ms database performance assertion.
        limits.ExtractionTimeLimit = TimeSpan.FromSeconds(10);
        await worker.RunOnceAsync(CancellationToken.None);

        extractor.MaxConcurrent.Should().Be(1, "the abandoned extraction must end before the next document starts");
        queue.Failed.Should().ContainSingle().Which.Should().Be((slow, "extraction_timeout", true));
        queue.Completed.Should().ContainSingle().Which.Should().Be(fast);
    }

    private static int slowCalls;

    [Fact]
    public async Task Content_above_the_size_cap_fails_without_retry_and_is_never_extracted()
    {
        var job = Job("huge");
        var extractor = new FakeExtractor((_, _) => Text("unused"));
        var (worker, queue, db, _) = await ArrangeAsync(extractor, content: _ => new MemoryStream(new byte[2048]), maxBytes: 1024, jobs: job);
        await using var _ = db;

        await worker.RunOnceAsync(CancellationToken.None);

        queue.Failed.Should().ContainSingle().Which.Should().Be((job, "content_too_large", false));
        extractor.MaxConcurrent.Should().Be(0);
    }

    [Fact]
    public async Task Content_that_no_longer_exists_fails_without_retry()
    {
        var job = Job("gone");
        var (worker, queue, db, _) = await ArrangeAsync(new FakeExtractor((_, _) => Text("unused")), content: _ => null, jobs: job);
        await using var _ = db;

        await worker.RunOnceAsync(CancellationToken.None);

        queue.Failed.Should().ContainSingle().Which.Should().Be((job, "content_unavailable", false));
    }

    [Fact]
    public async Task A_document_that_cannot_be_read_fails_without_retry()
    {
        var job = Job("broken");
        var (worker, queue, db, _) = await ArrangeAsync(
            new FakeExtractor((_, _) => throw new DocumentExtractionException("not a pdf")), jobs: job);
        await using var _ = db;

        await worker.RunOnceAsync(CancellationToken.None);

        queue.Failed.Should().ContainSingle().Which.Should().Be((job, "extraction_failed", false));
    }

    [Fact]
    public async Task An_unavailable_embedding_model_fails_with_a_retryable_outcome_and_writes_nothing()
    {
        var job = Job("boiler-contract");
        var (worker, queue, db, embeddings) = await ArrangeAsync(new FakeExtractor((_, _) => Text("Some text.")), jobs: job);
        await using var _ = db;
        embeddings.Fail = true;

        await worker.RunOnceAsync(CancellationToken.None);

        queue.Failed.Should().ContainSingle().Which.Should().Be((job, "embedding_unavailable", true));
        (await db.Passages.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task A_stop_request_from_the_host_is_not_reported_as_a_failure()
    {
        var (worker, queue, db, _) = await ArrangeAsync(
            new FakeExtractor((_, token) => { token.WaitHandle.WaitOne(5000); token.ThrowIfCancellationRequested(); return Text("x"); }), jobs: Job("a"));
        await using var _ = db;
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        var act = () => worker.RunOnceAsync(cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        queue.Failed.Should().BeEmpty("the lease expires and the queue hands the job out again");
    }
}
