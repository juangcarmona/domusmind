using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DomusMind.Api.Tests.Platform;
using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Indexing;
using DomusMind.Modules.Removals.Contracts;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace DomusMind.Api.Tests.Knowledge;

/// <summary>
/// The real Program.cs against PostgreSQL with both databases (ADR-0027, BR-REMOVAL-SURVIVES-RESTORE): publish a synthetic source,
/// search it, remove it, restore an older knowledge schema, restart, and confirm it stays denied. Only the owning module (none exists
/// yet) and the embedding model are replaced by synthetic stand-ins. The factory type argument is any type of the Api assembly, which
/// makes the factory run the entry point of that assembly (Program.cs); `Program` itself is ambiguous with the model stub.
/// </summary>
public sealed partial class KnowledgeRemovalEndToEndTests
{
    private const string Email = "owner@example.test";
    private const string Password = "Synthetic-Passw0rd!";
    private const string SearchPath = "/api/knowledge/search";

    private sealed class WordEmbeddings : IEmbeddingGenerator<string, Embedding<float>>
    {
        public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
            IEnumerable<string> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(new GeneratedEmbeddings<Embedding<float>>(values.Select(v => new Embedding<float>(Vector(v)))));

        private static float[] Vector(string text)
        {
            var vector = new float[768];
            foreach (var word in text.ToLowerInvariant().Split([' ', '.', ','], StringSplitOptions.RemoveEmptyEntries))
                vector[(uint)word.GetHashCode() % 768] += 1f;
            var norm = MathF.Sqrt(vector.Sum(x => x * x));
            return norm == 0 ? vector : vector.Select(x => x / norm).ToArray();
        }

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }

    private sealed class PermitsEverything : IPermittedVersionSource
    {
        public string OwningModule => "documents";

        public Task<IReadOnlyList<PermittedVersion>> PermittedVersionsAsync(KnowledgeCaller caller, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<PermittedVersion>>([new("documents", "boiler-contract", "v1"), new("documents", "garden-plan", "v1")]);
    }

    private static async Task<string> CreateDatabaseAsync(string admin, string purpose)
    {
        var name = $"{purpose}_e2e_{Guid.NewGuid():N}";
        await using var connection = new NpgsqlConnection(admin);
        await connection.OpenAsync();
        await using var create = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", connection);
        await create.ExecuteNonQueryAsync();
        return new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString;
    }

    private static WebApplicationFactory<DomusMind.Api.Auth.ProductionOriginBoundary> StartHost(string core, string ledger, string? documents = null,
        DomusMind.Modules.ModelGateway.Contracts.ILocalDocumentModel? localDocumentModel = null,
        Action<IServiceCollection>? configure = null) =>
        new WebApplicationFactory<DomusMind.Api.Auth.ProductionOriginBoundary>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:domusmind", core);
            builder.UseSetting("ConnectionStrings:removals", ledger);
            builder.UseSetting("BootstrapAdmin:Enabled", "true");
            builder.UseSetting("BootstrapAdmin:Email", Email);
            builder.UseSetting("BootstrapAdmin:Password", Password);
            builder.UseSetting("BootstrapAdmin:DisplayName", "Synthetic Owner");
            builder.UseSetting("Jwt:SigningKey", "dev-only-signing-key-for-the-end-to-end-test-0001");
            if (documents is not null)
            {
                builder.UseSetting("Documents:Enabled", "true");
                builder.UseSetting("Documents:PrivateRoot", documents);
                builder.UseSetting("Documents:NativeSearchEnabled", "true");
                builder.UseSetting("Documents:NativeAssistanceEnabled", "true");
                builder.UseSetting("Knowledge:NativeIndexingEnabled", "true");
                builder.UseSetting("Documents:NativePersonalQuestionsEnabled", "true");
            }
            builder.ConfigureServices(services =>
            {
                services.Replace(ServiceDescriptor.Scoped<IEmbeddingGenerator<string, Embedding<float>>, WordEmbeddings>());
                if (localDocumentModel is not null)
                    services.Replace(ServiceDescriptor.Singleton<DomusMind.Modules.ModelGateway.Contracts.ILocalDocumentModel>(localDocumentModel));
                if (documents is null) services.AddSingleton<IPermittedVersionSource, PermitsEverything>();
                configure?.Invoke(services);
            });
        });

    private static async Task<HttpClient> SignedInAsync(WebApplicationFactory<DomusMind.Api.Auth.ProductionOriginBoundary> host)
    {
        var client = host.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new { email = Email, password = Password });
        login.StatusCode.Should().Be(HttpStatusCode.OK, await login.Content.ReadAsStringAsync());
        var token = (await login.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("accessToken").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<SearchResult> SearchAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(SearchPath, new SearchKnowledgeRequest("boiler service contract", 5));
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<SearchResult>())!;
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<long> CountAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return Convert.ToInt64(await command.ExecuteScalarAsync());
    }

    [Fact]
    public async Task A_removed_source_stays_denied_after_an_older_knowledge_schema_is_restored_and_the_core_restarts()
    {
        var admin = await DomusMind.Api.Tests.Languages.PostgreSqlServer.AdminConnectionStringAsync();
        var core = await CreateDatabaseAsync(admin, "core");
        var ledger = await CreateDatabaseAsync(admin, "ledger");

        await using (var first = StartHost(core, ledger))
        {
            using var client = await SignedInAsync(first);
            using (var scope = first.Services.CreateScope())
            {
                var indexer = scope.ServiceProvider.GetRequiredService<PassageIndexer>();
                await indexer.IndexAsync("documents", "boiler-contract", "v1", [new PassageDraft("page 1", "The boiler service contract renews every March.")], default);
                await indexer.IndexAsync("documents", "garden-plan", "v1", [new PassageDraft("section Planting", "Tomatoes and basil go into the raised beds in May.")], default);
            }

            (await SearchAsync(client)).Passages.Should().Contain(p => p.SourceId == "boiler-contract");

            await ExecuteAsync(core, """
                DROP SCHEMA IF EXISTS backup CASCADE;
                CREATE SCHEMA backup;
                CREATE TABLE backup.sources AS TABLE knowledge.sources;
                CREATE TABLE backup.passages AS SELECT id, source_ref, version, ordinal, place, text, embedding FROM knowledge.passages;
                CREATE TABLE backup.memory_entries AS TABLE knowledge.memory_entries;
                CREATE TABLE backup.reconciliation_state AS TABLE knowledge.reconciliation_state;
                """);

            using (var scope = first.Services.CreateScope())
                await scope.ServiceProvider.GetRequiredService<IRemovalLedger>()
                    .RecordAsync(new NewRemoval("documents", "boiler-contract", RemovalReasons.Withdrawn, Retired: false), default);

            var afterRemoval = await SearchAsync(client);
            afterRemoval.Passages.Should().NotContain(p => p.SourceId == "boiler-contract", "the removal takes effect before the next read is answered");
        }

        // The older knowledge schema comes back, with the removed source published again; the ledger database is untouched.
        await ExecuteAsync(core, """
            DELETE FROM knowledge.passages; DELETE FROM knowledge.sources; DELETE FROM knowledge.memory_entries; DELETE FROM knowledge.reconciliation_state;
            INSERT INTO knowledge.sources SELECT * FROM backup.sources;
            INSERT INTO knowledge.passages (id, source_ref, version, ordinal, place, text, embedding)
                SELECT id, source_ref, version, ordinal, place, text, embedding FROM backup.passages;
            INSERT INTO knowledge.memory_entries SELECT * FROM backup.memory_entries;
            INSERT INTO knowledge.reconciliation_state SELECT * FROM backup.reconciliation_state;
            """);
        (await CountAsync(core, "SELECT count(*) FROM knowledge.sources WHERE source_id = 'boiler-contract' AND state = 'published'")).Should().Be(1);

        await using var second = StartHost(core, ledger);
        using var again = await SignedInAsync(second);

        // Program.cs started the guard before serving: the old row is blocked and its passages are gone before the first search.
        (await CountAsync(core, "SELECT count(*) FROM knowledge.sources WHERE source_id = 'boiler-contract' AND state = 'withdrawn'")).Should().Be(1);
        (await CountAsync(core, "SELECT count(*) FROM knowledge.passages p JOIN knowledge.sources s ON s.id = p.source_ref WHERE s.source_id = 'boiler-contract'")).Should().Be(0);
        var result = await SearchAsync(again);
        result.Passages.Should().NotContain(p => p.SourceId == "boiler-contract");
        result.Passages.Should().Contain(p => p.SourceId == "garden-plan", "sources the ledger does not name are unaffected");
    }
}
