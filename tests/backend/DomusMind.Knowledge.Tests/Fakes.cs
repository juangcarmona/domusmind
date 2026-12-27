using DomusMind.Modules.Knowledge;
using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Domain;
using DomusMind.Modules.Knowledge.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Pgvector;

namespace DomusMind.Knowledge.Tests;

/// <summary>
/// A deterministic embedding generator: a hashed bag of words, normalized. Texts that share words get close vectors.
/// A test can pin the vector of a text, make the generator fail, or count calls.
/// </summary>
internal sealed class FakeEmbeddingGenerator : IEmbeddingGenerator<string, Embedding<float>>
{
    private readonly Dictionary<string, float[]> pinned = new(StringComparer.Ordinal);

    public bool Fail { get; set; }

    public int Calls { get; private set; }

    public void Pin(string text, float[] vector) => pinned[text] = vector;

    public static float[] Axis(int index, float value = 1f)
    {
        var vector = new float[KnowledgeOptions.DefaultEmbeddingDimensions];
        vector[index] = value;
        return vector;
    }

    public static float[] BagOfWords(string text)
    {
        var vector = new float[KnowledgeOptions.DefaultEmbeddingDimensions];
        foreach (var word in text.ToLowerInvariant().Split([' ', '.', ',', ';', ':', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var hash = 2166136261u;
            foreach (var c in word) hash = (hash ^ c) * 16777619u;
            vector[hash % (uint)vector.Length] += 1f;
        }

        var norm = MathF.Sqrt(vector.Sum(x => x * x));
        if (norm > 0) for (var i = 0; i < vector.Length; i++) vector[i] /= norm;
        return vector;
    }

    public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
        IEnumerable<string> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default)
    {
        Calls++;
        if (Fail) throw new HttpRequestException("the embedding model is down");
        var result = new GeneratedEmbeddings<Embedding<float>>(
            values.Select(v => new Embedding<float>(pinned.TryGetValue(v, out var vector) ? vector : BagOfWords(v))));
        return Task.FromResult(result);
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}

internal sealed class FakeVersionSource(string owningModule, Func<KnowledgeCaller, IReadOnlyList<PermittedVersion>> permitted) : IPermittedVersionSource
{
    public string OwningModule => owningModule;

    public Task<IReadOnlyList<PermittedVersion>> PermittedVersionsAsync(KnowledgeCaller caller, CancellationToken cancellationToken) =>
        Task.FromResult(permitted(caller));
}

internal sealed class ThrowingVersionSource(string owningModule) : IPermittedVersionSource
{
    public string OwningModule => owningModule;

    public Task<IReadOnlyList<PermittedVersion>> PermittedVersionsAsync(KnowledgeCaller caller, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("the owning module is down");
}

/// <summary>Writes sources and passages straight into the tables, so a search test depends on the search only.</summary>
internal static class Seed
{
    public static async Task SourceAsync(
        KnowledgeDbContext db, FakeEmbeddingGenerator embeddings, string module, string sourceId, string version,
        params (string Place, string Text)[] passages)
    {
        await IndexProfileFence.SetAsync(db, new KnowledgeOptions().EmbeddingProfile, CancellationToken.None);
        var source = new KnowledgeSource
        {
            Id = KnowledgeSourceId.New(), OwningModule = module, SourceId = sourceId, CurrentVersion = version,
            State = KnowledgeSourceStates.Published, UpdatedAt = DateTimeOffset.UtcNow,
        };
        db.Sources.Add(source);
        for (var i = 0; i < passages.Length; i++)
        {
            var passage = new Passage
            {
                Id = PassageId.New(), SourceRef = source.Id, Version = version, Ordinal = i,
                Place = passages[i].Place, Text = passages[i].Text,
            };
            db.Passages.Add(passage);
            var vector = (await embeddings.GenerateAsync([passages[i].Text]))[0].Vector.ToArray();
            db.Entry(passage).Property<Vector>("Embedding").CurrentValue = new Vector(vector);
        }

        await db.SaveChangesAsync();
    }

    public static async Task<KnowledgeDbContext> MigratedAsync(TestServer server)
    {
        var db = new KnowledgeDbContext(KnowledgePersistence.Options(await server.CreateDatabaseAsync("knowledge")));
        await db.Database.MigrateAsync();
        return db;
    }
}

/// <summary>A read gate that is always open, for tests of services that are not about removals.</summary>
internal sealed class OpenGate : DomusMind.Modules.Knowledge.Removal.IKnowledgeReadGate
{
    public Task<bool> IsOpenAsync(CancellationToken cancellationToken) => Task.FromResult(true);
}
