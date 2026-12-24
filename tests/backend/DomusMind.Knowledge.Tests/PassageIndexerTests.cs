using DomusMind.Modules.Knowledge.Indexing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Knowledge.Tests;

/// <summary>Re-indexing replaces the passages of a source in one transaction that also records the version (ADR-0021 decision 2).</summary>
[Collection(ServerCollection.Name)]
public sealed class PassageIndexerTests(TestServer server)
{
    private static PassageDraft[] Drafts(params string[] texts) => texts.Select((t, i) => new PassageDraft($"page {i + 1}", t)).ToArray();

    private async Task<(PassageIndexer Indexer, DomusMind.Modules.Knowledge.Infrastructure.KnowledgeDbContext Db, FakeEmbeddingGenerator Embeddings)> ArrangeAsync()
    {
        var db = await Seed.MigratedAsync(server);
        var embeddings = new FakeEmbeddingGenerator();
        return (new PassageIndexer(db, new PassageEmbedder(embeddings), TimeProvider.System, new OpenGate()), db, embeddings);
    }

    [Fact]
    public async Task A_new_source_is_recorded_published_with_its_passages_and_embeddings()
    {
        var (indexer, db, _) = await ArrangeAsync();
        await using var _ = db;

        await indexer.IndexAsync("documents", "boiler-contract", "v1", Drafts("First passage text.", "Second passage text."), CancellationToken.None);

        var source = await db.Sources.AsNoTracking().SingleAsync();
        source.Should().BeEquivalentTo(new { OwningModule = "documents", SourceId = "boiler-contract", CurrentVersion = "v1", State = "published" });
        var passages = await db.Passages.AsNoTracking().OrderBy(p => p.Ordinal).ToListAsync();
        passages.Select(p => (p.Ordinal, p.Place, p.Version)).Should().Equal((0, "page 1", "v1"), (1, "page 2", "v1"));
        (await db.Database.SqlQueryRaw<long>("SELECT count(*) AS \"Value\" FROM knowledge.passages WHERE embedding IS NOT NULL").SingleAsync()).Should().Be(2);
    }

    [Fact]
    public async Task A_new_version_replaces_the_passages_of_the_old_one_and_updates_the_source()
    {
        var (indexer, db, _) = await ArrangeAsync();
        await using var _ = db;
        await indexer.IndexAsync("documents", "boiler-contract", "v1", Drafts("Old one.", "Old two.", "Old three."), CancellationToken.None);

        await indexer.IndexAsync("documents", "boiler-contract", "v2", Drafts("New one.", "New two."), CancellationToken.None);

        (await db.Sources.AsNoTracking().SingleAsync()).CurrentVersion.Should().Be("v2");
        (await db.Passages.AsNoTracking().OrderBy(p => p.Ordinal).ToListAsync()).Select(p => (p.Version, p.Text))
            .Should().Equal(("v2", "New one."), ("v2", "New two."));
    }

    [Fact]
    public async Task Indexing_the_same_version_again_replaces_rather_than_duplicates()
    {
        var (indexer, db, _) = await ArrangeAsync();
        await using var _ = db;
        await indexer.IndexAsync("documents", "boiler-contract", "v1", Drafts("One.", "Two."), CancellationToken.None);

        await indexer.IndexAsync("documents", "boiler-contract", "v1", Drafts("One.", "Two."), CancellationToken.None);

        (await db.Passages.CountAsync()).Should().Be(2);
        (await db.Sources.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task When_the_embedding_model_is_down_nothing_changes_and_the_failure_is_retryable()
    {
        var (indexer, db, embeddings) = await ArrangeAsync();
        await using var _ = db;
        await indexer.IndexAsync("documents", "boiler-contract", "v1", Drafts("Old one."), CancellationToken.None);
        embeddings.Fail = true;

        var act = () => indexer.IndexAsync("documents", "boiler-contract", "v2", Drafts("New one."), CancellationToken.None);

        await act.Should().ThrowAsync<EmbeddingUnavailableException>();
        (await db.Sources.AsNoTracking().SingleAsync()).CurrentVersion.Should().Be("v1");
        (await db.Passages.AsNoTracking().SingleAsync()).Text.Should().Be("Old one.");
    }

    [Fact]
    public async Task A_failure_while_writing_rolls_the_whole_replacement_back()
    {
        var (indexer, db, _) = await ArrangeAsync();
        await using var _ = db;
        await indexer.IndexAsync("documents", "boiler-contract", "v1", Drafts("Old one."), CancellationToken.None);
        var tooLongPlace = new string('x', 500);

        var act = () => indexer.IndexAsync("documents", "boiler-contract", "v2", [new PassageDraft(tooLongPlace, "New one.")], CancellationToken.None);

        await act.Should().ThrowAsync<Exception>();
        db.ChangeTracker.Clear();
        (await db.Sources.AsNoTracking().SingleAsync()).CurrentVersion.Should().Be("v1");
        (await db.Passages.AsNoTracking().SingleAsync()).Text.Should().Be("Old one.");
    }

    [Theory]
    [InlineData("withdrawn")]
    [InlineData("retired")]
    public async Task A_withdrawn_or_retired_source_is_not_indexed_again(string state)
    {
        var (indexer, db, _) = await ArrangeAsync();
        await using var _ = db;
        await indexer.IndexAsync("documents", "boiler-contract", "v1", Drafts("Old one."), CancellationToken.None);
        db.Sources.Single().State = state;
        await db.SaveChangesAsync();

        var act = () => indexer.IndexAsync("documents", "boiler-contract", "v2", Drafts("New one."), CancellationToken.None);

        await act.Should().ThrowAsync<SourceNotPublishableException>();
        (await db.Passages.AsNoTracking().SingleAsync()).Text.Should().Be("Old one.");
    }
}
