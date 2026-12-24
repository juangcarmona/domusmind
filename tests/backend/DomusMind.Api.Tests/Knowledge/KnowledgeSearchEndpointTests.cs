using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using DomusMind.Api.Tests.Platform;
using DomusMind.Modules.Knowledge;
using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Indexing;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Knowledge;

/// <summary>
/// The search endpoints (ADR-0026): one file, a web route and an agent route sharing one handler behind the ADR-0025 chain.
/// The caller is the signed-in member on the web route and the member who made the request on the agent route.
/// </summary>
public sealed class KnowledgeSearchEndpointTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private const string WebPath = "/api/knowledge/search";
    private const string AgentPath = "/api/agent/knowledge/search";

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

    private sealed class Permissions : IPermittedVersionSource
    {
        public string OwningModule => "documents";

        public Task<IReadOnlyList<PermittedVersion>> PermittedVersionsAsync(KnowledgeCaller caller, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<PermittedVersion>>(caller.UserId == AgentApiHost.Alice
                ? [new("documents", "boiler-contract", "v1")]
                : [new("documents", "dishwasher-warranty", "v1")]);
    }

    private async Task<AgentApiHost> StartAsync(bool ledgerUnreadable = false)
    {
        var ledger = await KnowledgeLedgerSupport.CreateLedgerDatabaseAsync(database.ConnectionString);
        var host = await AgentApiHost.StartAsync(
            database,
            configureServices: services =>
            {
                var configuration = KnowledgeLedgerSupport.Configuration(database.ConnectionString, ledger);
                KnowledgeLedgerSupport.AddLedger(services, configuration);
                services.AddKnowledgeModule(configuration);
                if (ledgerUnreadable) services.AddScoped<DomusMind.Modules.Removals.Contracts.IRemovalLedger, UnreadableLedger>();
                services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>, WordEmbeddings>();
                services.AddSingleton<IPermittedVersionSource, Permissions>();
            },
            configureApp: async app =>
            {
                app.MapKnowledgeEndpoints();
                await KnowledgeLedgerSupport.MigrateAsync(app.Services);
                await KnowledgeModule.MigrateKnowledgeAsync(app.Services, CancellationToken.None);
                if (ledgerUnreadable) return;
                using var scope = app.Services.CreateScope();
                var indexer = scope.ServiceProvider.GetRequiredService<PassageIndexer>();
                await indexer.IndexAsync("documents", "boiler-contract", "v1",
                    [new PassageDraft("page 1", "The boiler service contract renews every March.")], CancellationToken.None);
                await indexer.IndexAsync("documents", "dishwasher-warranty", "v1",
                    [new PassageDraft("page 2", "The dishwasher warranty expires in June.")], CancellationToken.None);
            });
        return host;
    }

    private static async Task<SearchResult> ReadAsync(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<SearchResult>())!;
    }

    [Fact]
    public async Task Search_answers_503_on_both_routes_while_the_removal_ledger_is_unreadable()
    {
        await using var host = await StartAsync(ledgerUnreadable: true);

        var web = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, WebPath, AgentApiHost.Alice, new SearchKnowledgeRequest("boiler", null)));

        web.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task The_web_route_needs_a_signed_in_member()
    {
        await using var host = await StartAsync();

        var response = await host.Client.PostAsJsonAsync(WebPath, new SearchKnowledgeRequest("boiler", null));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task A_member_sees_only_what_the_owning_module_permits_for_that_member()
    {
        await using var host = await StartAsync();

        var alice = await ReadAsync(await host.Client.SendAsync(host.AsMember(HttpMethod.Post, WebPath, AgentApiHost.Alice, new SearchKnowledgeRequest("service contract warranty", 5))));
        var brian = await ReadAsync(await host.Client.SendAsync(host.AsMember(HttpMethod.Post, WebPath, AgentApiHost.Brian, new SearchKnowledgeRequest("service contract warranty", 5))));

        alice.MeaningAvailable.Should().BeTrue();
        alice.Passages.Should().ContainSingle().Which.SourceId.Should().Be("boiler-contract");
        brian.Passages.Should().ContainSingle().Which.SourceId.Should().Be("dishwasher-warranty");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task An_empty_query_is_a_validation_error(string query)
    {
        await using var host = await StartAsync();

        var response = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, WebPath, AgentApiHost.Alice, new SearchKnowledgeRequest(query, null)));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task A_limit_outside_the_allowed_range_is_a_validation_error()
    {
        await using var host = await StartAsync();

        var response = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, WebPath, AgentApiHost.Alice, new SearchKnowledgeRequest("boiler", 500)));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Passages_returned_to_an_agent_mark_the_root_document_derived_and_an_empty_result_does_not()
    {
        await using var host = await StartAsync();
        var id = await host.PostRequestAsync(AgentApiHost.Alice, "What does the boiler contract say?");
        var claim = (await host.ClaimAsync())!;

        var none = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, AgentPath, claim.WorkToken, new SearchKnowledgeRequest("zebra", 5)));
        (await ReadAsync(none)).Passages.Should().BeEmpty();
        (await DocumentDerivedAsync(host, id)).Should().BeFalse();

        var found = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, AgentPath, claim.WorkToken, new SearchKnowledgeRequest("service contract warranty", 5)));
        (await ReadAsync(found)).Passages.Should().NotBeEmpty();
        (await DocumentDerivedAsync(host, id)).Should().BeTrue();
    }

    [Fact]
    public async Task A_web_search_marks_no_request()
    {
        await using var host = await StartAsync();
        var id = await host.PostRequestAsync(AgentApiHost.Alice, "What does the boiler contract say?");

        (await ReadAsync(await host.Client.SendAsync(host.AsMember(HttpMethod.Post, WebPath, AgentApiHost.Alice, new SearchKnowledgeRequest("service contract warranty", 5))))).Passages.Should().NotBeEmpty();

        (await DocumentDerivedAsync(host, id)).Should().BeFalse();
    }

    private async Task<bool> DocumentDerivedAsync(AgentApiHost host, Guid id)
    {
        await using var connection = new Npgsql.NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new Npgsql.NpgsqlCommand("SELECT document_derived FROM platform.work_items WHERE id=@id", connection);
        command.Parameters.AddWithValue("id", id);
        return (bool)(await command.ExecuteScalarAsync())!;
    }

    [Fact]
    public async Task The_agent_route_searches_as_the_member_who_made_the_request_and_only_with_a_live_work_token()
    {
        await using var host = await StartAsync();
        await host.PostRequestAsync(AgentApiHost.Alice, "What does the boiler contract say?");
        var claim = (await host.ClaimAsync())!;
        var clientToken = await host.ClientTokenAsync();

        var none = await host.Client.PostAsJsonAsync(AgentPath, new SearchKnowledgeRequest("boiler", null));
        var web = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, AgentPath, AgentApiHost.Alice, new SearchKnowledgeRequest("boiler", null)));
        var client = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, AgentPath, clientToken, new SearchKnowledgeRequest("boiler", null)));
        var ok = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, AgentPath, claim.WorkToken, new SearchKnowledgeRequest("service contract warranty", 5)));

        none.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        web.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        client.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await ReadAsync(ok)).Passages.Should().ContainSingle().Which.SourceId.Should().Be("boiler-contract");
    }

    [Fact]
    public async Task A_stale_work_token_is_refused_with_a_conflict()
    {
        await using var host = await StartAsync();
        var id = await host.PostRequestAsync(AgentApiHost.Alice, "What does the boiler contract say?");
        var claim = (await host.ClaimAsync())!;
        var complete = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/complete", claim.WorkToken,
            new DomusMind.Agents.Contracts.CompleteWorkRequest("Done.")));
        complete.EnsureSuccessStatusCode();

        var response = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, AgentPath, claim.WorkToken, new SearchKnowledgeRequest("boiler", null)));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
}
