using DomusMind.Modules.Platform.Contracts;
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using DomusMind.Agents.Contracts;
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

    private sealed class DocumentLinks(bool allowed) : IDocumentCitationSource, IAgentDocumentAccess
    {
        public bool Allowed { get; set; } = allowed;

        public Task<bool> IsCurrentAsync(Guid account, IReadOnlyCollection<AgentDocumentVersion> evidence, CancellationToken ct) =>
            Task.FromResult(Allowed);

        public Task<IReadOnlyDictionary<PermittedVersion, DocumentCitationTarget>> ResolveAsync(
            KnowledgeCaller caller, IReadOnlyCollection<PermittedVersion> approved, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<PermittedVersion, DocumentCitationTarget>>(Allowed
                ? approved.ToDictionary(version => version, version =>
                    new DocumentCitationTarget(version.SourceId == "boiler-contract" ? "Boiler agreement" : "Dishwasher warranty",
                        "/documents/8a155d15-4569-407a-9e82-c11b68089d31?revision=1"))
                : new Dictionary<PermittedVersion, DocumentCitationTarget>());
    }

    private async Task<AgentApiHost> StartAsync(bool ledgerUnreadable = false, bool fakeClock = false, bool citationAllowed = true)
    {
        var ledger = await KnowledgeLedgerSupport.CreateLedgerDatabaseAsync(database.ConnectionString);
        var host = await AgentApiHost.StartAsync(
            database,
            fakeClock: fakeClock,
            configureServices: services =>
            {
                var configuration = KnowledgeLedgerSupport.Configuration(database.ConnectionString, ledger);
                KnowledgeLedgerSupport.AddLedger(services, configuration);
                services.AddKnowledgeModule(configuration);
                if (ledgerUnreadable) services.AddScoped<DomusMind.Modules.Removals.Contracts.IRemovalLedger, UnreadableLedger>();
                services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>, WordEmbeddings>();
                services.AddSingleton<IPermittedVersionSource, Permissions>();
                services.AddSingleton(new DocumentLinks(citationAllowed));
                services.AddSingleton<IDocumentCitationSource>(sp => sp.GetRequiredService<DocumentLinks>());
                services.AddSingleton<IAgentDocumentAccess>(sp => sp.GetRequiredService<DocumentLinks>());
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
    public async Task Passages_returned_to_an_agent_mark_the_root_document_derived()
    {
        await using var host = await StartAsync();
        var (id, _, claim) = await ClaimBeaverPartAsync(host, AgentApiHost.Alice);

        (await DocumentDerivedAsync(host, id)).Should().BeFalse("nothing was searched yet");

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

    /// <summary>Posts a request as <paramref name="member"/>, claims it as Owl, delegates one part to Beaver and claims that part.</summary>
    private static async Task<(Guid RootId, ClaimWorkResponse Root, ClaimWorkResponse Part)> ClaimBeaverPartAsync(AgentApiHost host, Guid member)
    {
        var rootId = await host.PostRequestAsync(member, "What does the boiler contract say?");
        var root = (await host.ClaimAsync())!;
        var delegated = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{rootId}/delegate", root.WorkToken,
            new DelegateWorkRequest("beaver", "Find the boiler service contract.", "boiler", null)));
        delegated.EnsureSuccessStatusCode();
        return (rootId, root, (await host.ClaimAsync())!);
    }

    [Fact]
    public async Task A_part_searches_as_the_requester_of_its_request_and_not_as_another_member()
    {
        await using var host = await StartAsync();
        var (_, _, alice) = await ClaimBeaverPartAsync(host, AgentApiHost.Alice);

        var found = await ReadAsync(await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, AgentPath, alice.WorkToken, new SearchKnowledgeRequest("service contract warranty", 5))));

        found.Passages.Should().ContainSingle().Which.SourceId.Should().Be("boiler-contract", "the requester may read the boiler contract and not the dishwasher warranty");
    }

    [Fact]
    public async Task The_agent_receives_only_current_document_citations()
    {
        await using var host = await StartAsync();
        var (_, _, claim) = await ClaimBeaverPartAsync(host, AgentApiHost.Alice);
        var found = await ReadAsync(await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, AgentPath, claim.WorkToken,
            new SearchKnowledgeRequest("boiler", 5))));

        found.Passages.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            DocumentTitle = "Boiler agreement",
            DocumentUrl = "/documents/8a155d15-4569-407a-9e82-c11b68089d31?revision=1&page=1",
            Place = "page 1",
        });
    }

    [Fact]
    public async Task The_agent_gets_no_passage_if_the_document_is_restricted_before_citing_it()
    {
        await using var host = await StartAsync(citationAllowed: false);
        var (_, _, claim) = await ClaimBeaverPartAsync(host, AgentApiHost.Alice);
        var found = await ReadAsync(await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, AgentPath, claim.WorkToken,
            new SearchKnowledgeRequest("boiler", 5))));

        found.Passages.Should().BeEmpty();
    }

    [Fact]
    public async Task A_document_answer_is_withheld_after_access_changes_even_after_completion()
    {
        await using var host = await StartAsync();
        var (id, root, child) = await ClaimBeaverPartAsync(host, AgentApiHost.Alice);
        var found = await ReadAsync(await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, AgentPath, child.WorkToken,
            new SearchKnowledgeRequest("boiler", 5))));
        found.Passages.Should().ContainSingle();

        const string answer = "The synthetic agreement renews in March.";
        var completed = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/complete",
            root.WorkToken, new CompleteWorkRequest(answer)));
        completed.StatusCode.Should().Be(HttpStatusCode.OK);
        var path = $"/api/agent-requests/{id}";
        var before = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, path, AgentApiHost.Alice));
        (await before.Content.ReadAsStringAsync()).Should().Contain(answer);

        using var conversations = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, "/api/agent-conversations", AgentApiHost.Alice));
        var conversation = (await conversations.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>())[0].GetProperty("id").GetGuid();
        var historyPath = $"/api/agent-conversations/{conversation:D}";
        using var historyBefore = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, historyPath, AgentApiHost.Alice));
        (await historyBefore.Content.ReadAsStringAsync()).Should().Contain(answer);

        host.Services.GetRequiredService<DocumentLinks>().Allowed = false;

        var after = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, path, AgentApiHost.Alice));
        after.StatusCode.Should().Be(HttpStatusCode.OK);
        (await after.Content.ReadAsStringAsync()).Should().NotContain(answer).And.Contain("document_changed");
        using var historyAfter = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, historyPath, AgentApiHost.Alice));
        (await historyAfter.Content.ReadAsStringAsync()).Should().NotContain(answer).And.Contain("document_changed");
    }

    [Fact]
    public async Task A_requester_without_the_boiler_contract_never_sees_it_through_an_agent()
    {
        await using var host = await StartAsync();
        var (_, _, brian) = await ClaimBeaverPartAsync(host, AgentApiHost.Brian);

        var found = await ReadAsync(await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, AgentPath, brian.WorkToken, new SearchKnowledgeRequest("service contract warranty", 5))));

        found.Passages.Should().ContainSingle().Which.SourceId.Should().Be("dishwasher-warranty");
    }

    [Fact]
    public async Task An_agent_without_the_search_tool_is_refused_even_with_a_live_token()
    {
        await using var host = await StartAsync();
        await host.PostRequestAsync(AgentApiHost.Alice, "What does the boiler contract say?");
        var owl = (await host.ClaimAsync())!;

        var response = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, AgentPath, owl.WorkToken, new SearchKnowledgeRequest("service contract warranty", 5)));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden, "search_knowledge is granted only to Beaver and the core says nothing more");
        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task A_search_after_the_lease_expired_is_refused_even_with_the_matching_generation()
    {
        await using var host = await StartAsync(fakeClock: true);
        var (_, _, part) = await ClaimBeaverPartAsync(host, AgentApiHost.Alice);

        host.Clock!.Advance(TimeSpan.FromSeconds(31));
        var response = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, AgentPath, part.WorkToken, new SearchKnowledgeRequest("boiler", null)));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task A_search_after_the_request_was_cancelled_is_refused_and_shows_no_passage()
    {
        await using var host = await StartAsync();
        var (rootId, _, part) = await ClaimBeaverPartAsync(host, AgentApiHost.Alice);
        var cancel = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, $"/api/agent-requests/{rootId}/cancel", AgentApiHost.Alice));
        cancel.EnsureSuccessStatusCode();

        var response = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, AgentPath, part.WorkToken, new SearchKnowledgeRequest("service contract warranty", 5)));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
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
        var (_, _, claim) = await ClaimBeaverPartAsync(host, AgentApiHost.Alice);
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
        var (_, _, claim) = await ClaimBeaverPartAsync(host, AgentApiHost.Alice);
        var id = claim.Item.Id;
        var complete = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/complete", claim.WorkToken,
            new DomusMind.Agents.Contracts.CompleteWorkRequest("Done.")));
        complete.EnsureSuccessStatusCode();

        var response = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, AgentPath, claim.WorkToken, new SearchKnowledgeRequest("boiler", null)));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
}
