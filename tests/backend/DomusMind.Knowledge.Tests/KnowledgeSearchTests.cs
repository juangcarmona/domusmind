using DomusMind.Modules.Knowledge;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Indexing;
using DomusMind.Modules.Knowledge.Search;

namespace DomusMind.Knowledge.Tests;

/// <summary>Scoped search over synthetic passages (BR-SEARCH-ONLY-WITHIN-SCOPE): the scope is fixed first, then exact vector and full-text ranking.</summary>
[Collection(ServerCollection.Name)]
public sealed class KnowledgeSearchTests(TestServer server)
{
    private const string Boiler = "The boiler service contract renews every March and covers one annual inspection.";
    private const string Dishwasher = "The dishwasher warranty expires in June and excludes damage from hard water.";
    private const string Garden = "Tomatoes and basil go into the raised beds in May.";
    private const string HiddenBoiler = "Boiler service contract renewal: the boiler service contract renews every March, boiler service contract number 4471.";

    private static PermittedScope Scope(params (string Source, string Version)[] versions) =>
        (PermittedScope)Activator.CreateInstance(
            typeof(PermittedScope), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance, null,
            [(IReadOnlyList<PermittedVersion>)versions.Select(v => new PermittedVersion("documents", v.Source, v.Version)).ToList()], null)!;

    private async Task<(KnowledgeSearch Search, DomusMind.Modules.Knowledge.Infrastructure.KnowledgeDbContext Db, FakeEmbeddingGenerator Embeddings)> ArrangeAsync()
    {
        var db = await Seed.MigratedAsync(server);
        var embeddings = new FakeEmbeddingGenerator();
        await Seed.SourceAsync(db, embeddings, "documents", "boiler-contract", "v1", ("page 1", Boiler));
        await Seed.SourceAsync(db, embeddings, "documents", "dishwasher-warranty", "v1", ("page 2", Dishwasher));
        await Seed.SourceAsync(db, embeddings, "documents", "garden-plan", "v1", ("section Planting", Garden));
        return (new KnowledgeSearch(db, new PassageEmbedder(embeddings), new OpenGate()), db, embeddings);
    }

    private static PermittedScope Everything() =>
        Scope(("boiler-contract", "v1"), ("dishwasher-warranty", "v1"), ("garden-plan", "v1"));

    [Fact]
    public async Task A_configured_1024_dimension_model_can_index_and_search_an_empty_index()
    {
        await using var db = await Seed.MigratedAsync(server);
        var embeddings = new FakeEmbeddingGenerator();

        var vector = new float[1024];
        vector[0] = 1;
        const string text = "The boiler control sensor was replaced.";
        const string query = "boiler inspection";
        embeddings.Pin(text, vector);
        embeddings.Pin(query, vector);
        var embedder = new PassageEmbedder(embeddings,
            Options.Create(new KnowledgeOptions { EmbeddingDimensions = 1024 }));
        var indexer = new PassageIndexer(db, embedder, TimeProvider.System, new OpenGate());
        await indexer.IndexAsync("documents", "boiler-service", "v2", [new("page 1", text)], CancellationToken.None);

        var search = new KnowledgeSearch(db, embedder, new OpenGate());
        var result = await search.SearchAsync(Scope(("boiler-service", "v2")),
            query, 10, CancellationToken.None);
        result.MeaningAvailable.Should().BeTrue();
        result.Passages.Should().ContainSingle().Which.SourceId.Should().Be("boiler-service");
    }

    [Theory]
    [InlineData("another-model", "", false)]
    [InlineData("nomic-embed-text", "new-weights", false)]
    [InlineData("nomic-embed-text", "", true)]
    public async Task Incompatible_or_legacy_vectors_refuse_hybrid_search_and_writes(
        string model, string revision, bool legacy)
    {
        var (_, db, embeddings) = await ArrangeAsync();
        await using var disposable = db;
        if (legacy)
            await db.IndexProfile.ExecuteUpdateAsync(update => update.SetProperty(row => row.Profile, (string?)null));

        var embedder = new PassageEmbedder(embeddings, Options.Create(new KnowledgeOptions
        {
            EmbeddingModel = model, EmbeddingRevision = revision,
        }));
        var indexer = new PassageIndexer(db, embedder, TimeProvider.System, new OpenGate());
        var search = new KnowledgeSearch(db, embedder, new OpenGate());
        var oldCount = await db.Passages.CountAsync();
        var calls = embeddings.Calls;

        var result = await search.SearchAsync(Everything(), "boiler", 5, CancellationToken.None);
        result.MeaningAvailable.Should().BeFalse();
        result.Passages.Should().BeEmpty();

        var write = () => indexer.IndexAsync("documents", "boiler-contract", "v2", [new("page 1", "New contract")], CancellationToken.None);
        await write.Should().ThrowAsync<EmbeddingProfileMismatchException>();
        (await db.Passages.CountAsync()).Should().Be(oldCount);
        embeddings.Calls.Should().Be(calls);

        var textSearch = await search.SearchAsync(Everything(), "boiler", 5, CancellationToken.None, textOnly: true);
        textSearch.Passages.Should().ContainSingle().Which.SourceId.Should().Be("boiler-contract");
        embeddings.Calls.Should().Be(calls);
    }

    [Fact]
    public async Task A_missing_scope_is_refused()
    {
        var (search, db, _) = await ArrangeAsync();
        await using var _ = db;

        var act = () => search.SearchAsync(null!, "boiler", 5, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task An_empty_scope_returns_nothing_even_though_matching_passages_exist()
    {
        var (search, db, _) = await ArrangeAsync();
        await using var _ = db;

        var result = await search.SearchAsync(Scope(), "boiler service contract", 5, CancellationToken.None);

        result.Passages.Should().BeEmpty();
        result.MeaningAvailable.Should().BeTrue("an empty scope is an answer, not an outage");
    }

    [Fact]
    public async Task Every_passage_names_its_source_version_and_place()
    {
        var (search, db, _) = await ArrangeAsync();
        await using var _ = db;

        var result = await search.SearchAsync(Everything(), "dishwasher warranty June", 5, CancellationToken.None);

        var top = result.Passages.First();
        top.Should().BeEquivalentTo(new { OwningModule = "documents", SourceId = "dishwasher-warranty", Version = "v1", Place = "page 2", Text = Dishwasher });
        result.Passages.Should().OnlyContain(p => p.SourceId != "" && p.Version != "" && p.Place != "");
    }

    [Fact]
    public async Task A_document_outside_the_scope_does_not_shape_results_order_count_or_excerpts()
    {
        var (search, db, embeddings) = await ArrangeAsync();
        await using var _ = db;
        var before = await search.SearchAsync(Everything(), "boiler service contract renewal", 5, CancellationToken.None);

        await Seed.SourceAsync(db, embeddings, "documents", "hidden-insurance", "v1", ("page 1", HiddenBoiler));
        var after = await search.SearchAsync(Everything(), "boiler service contract renewal", 5, CancellationToken.None);

        after.Should().BeEquivalentTo(before, o => o.WithStrictOrdering());
        after.Passages.Should().NotContain(p => p.SourceId == "hidden-insurance" || p.Text.Contains("4471"));
        after.Passages.Should().HaveCount(3, "the count reflects only the permitted passages");
    }

    [Fact]
    public async Task The_hidden_document_is_found_once_the_scope_names_it()
    {
        var (search, db, embeddings) = await ArrangeAsync();
        await using var _ = db;
        await Seed.SourceAsync(db, embeddings, "documents", "hidden-insurance", "v1", ("page 1", HiddenBoiler));

        var result = await search.SearchAsync(
            Scope(("boiler-contract", "v1"), ("hidden-insurance", "v1")), "boiler service contract renewal", 5, CancellationToken.None);

        result.Passages.First().SourceId.Should().Be("hidden-insurance");
    }

    [Fact]
    public async Task A_replaced_version_is_not_returned_and_the_new_one_appears_only_when_the_scope_names_it()
    {
        var (search, db, embeddings) = await ArrangeAsync();
        await using var _ = db;
        var source = db.Sources.Single(s => s.SourceId == "boiler-contract");
        source.CurrentVersion = "v2";
        var next = new DomusMind.Modules.Knowledge.Domain.Passage
        {
            Id = DomusMind.Modules.Knowledge.Domain.PassageId.New(), SourceRef = source.Id, Version = "v2", Ordinal = 0, Place = "page 1",
            Text = "Boiler service contract, version two: renews every April.",
        };
        db.Passages.Add(next);
        db.Entry(next).Property<Pgvector.Vector>("Embedding").CurrentValue = new Pgvector.Vector(FakeEmbeddingGenerator.BagOfWords(next.Text));
        await db.SaveChangesAsync();

        var oldScope = await search.SearchAsync(Scope(("boiler-contract", "v1")), "boiler service contract", 5, CancellationToken.None);
        var newScope = await search.SearchAsync(Scope(("boiler-contract", "v2")), "boiler service contract", 5, CancellationToken.None);

        oldScope.Passages.Should().BeEmpty("v1 is no longer the current version, even if its rows were left behind");
        newScope.Passages.Should().ContainSingle().Which.Version.Should().Be("v2");
        embeddings.Calls.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task A_version_the_scope_names_but_that_is_not_indexed_returns_nothing()
    {
        var (search, db, _) = await ArrangeAsync();
        await using var _ = db;

        var result = await search.SearchAsync(Scope(("boiler-contract", "v9")), "boiler service contract", 5, CancellationToken.None);

        result.Passages.Should().BeEmpty();
    }

    [Fact]
    public async Task A_withdrawn_source_is_not_returned_even_when_the_scope_names_it()
    {
        var (search, db, _) = await ArrangeAsync();
        await using var _ = db;
        db.Sources.Single(s => s.SourceId == "boiler-contract").State = KnowledgeSourceStates.Withdrawn;
        await db.SaveChangesAsync();

        var result = await search.SearchAsync(Everything(), "boiler service contract", 5, CancellationToken.None);

        result.Passages.Should().NotContain(p => p.SourceId == "boiler-contract");
    }

    [Fact]
    public async Task When_the_embedding_model_cannot_answer_the_result_says_so_and_holds_no_text_matches()
    {
        var (search, db, embeddings) = await ArrangeAsync();
        await using var _ = db;
        embeddings.Fail = true;

        var result = await search.SearchAsync(Everything(), "boiler service contract", 5, CancellationToken.None);

        result.MeaningAvailable.Should().BeFalse();
        result.Passages.Should().BeEmpty("the exact words of the boiler passage match, and still no text fallback is allowed");
    }

    [Fact]
    public async Task Exact_vector_ranking_and_full_text_ranking_are_fused_over_the_permitted_rows()
    {
        var db = await Seed.MigratedAsync(server);
        await using var _ = db;
        var embeddings = new FakeEmbeddingGenerator();
        const string TextOnly = "alpha beta appear here in words only";
        const string VectorOnly = "a note about something close in meaning";
        const string Far = "an unrelated sentence about nothing";
        embeddings.Pin("alpha beta", FakeEmbeddingGenerator.Axis(0));
        embeddings.Pin(TextOnly, FakeEmbeddingGenerator.Axis(1));
        embeddings.Pin(VectorOnly, FakeEmbeddingGenerator.Axis(0, 0.99f));
        embeddings.Pin(Far, FakeEmbeddingGenerator.Axis(0, -1f));
        await Seed.SourceAsync(db, embeddings, "documents", "d1", "v1", ("page 1", TextOnly));
        await Seed.SourceAsync(db, embeddings, "documents", "d2", "v1", ("page 1", VectorOnly));
        await Seed.SourceAsync(db, embeddings, "documents", "d3", "v1", ("page 1", Far));
        var search = new KnowledgeSearch(db, new PassageEmbedder(embeddings), new OpenGate());

        var result = await search.SearchAsync(Scope(("d1", "v1"), ("d2", "v1"), ("d3", "v1")), "alpha beta", 10, CancellationToken.None);

        result.Passages.Select(p => p.SourceId).Should().Equal("d1", "d2", "d3");
        result.Passages[0].Score.Should().BeGreaterThan(result.Passages[1].Score);
    }

    [Fact]
    public async Task The_limit_caps_the_number_of_passages()
    {
        var (search, db, _) = await ArrangeAsync();
        await using var _ = db;

        var result = await search.SearchAsync(Everything(), "the", 2, CancellationToken.None);

        result.Passages.Should().HaveCountLessThanOrEqualTo(2);
    }
}
