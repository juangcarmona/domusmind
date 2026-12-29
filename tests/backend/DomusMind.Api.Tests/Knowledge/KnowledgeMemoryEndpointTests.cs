using System.Net;
using System.Net.Http.Json;
using DomusMind.Api.Tests.Platform;
using DomusMind.Modules.Knowledge;
using DomusMind.Modules.Knowledge.Contracts;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DomusMind.Api.Tests.Knowledge;

/// <summary>
/// Memory and handoff endpoints (ADR-0026). Agents work through the work-token routes as <c>session:{work item}</c>; members use the
/// web routes as <c>member:{id}</c>. Nothing here needs a model: the embedding generator fails on every call.
/// </summary>
public sealed partial class KnowledgeMemoryEndpointTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private const string AgentMemory = "/api/agent/memory";
    private const string AgentHandoffs = "/api/agent/handoffs";
    private const string WebMemory = "/api/knowledge/memory";

    private sealed class BrokenEmbeddings : IEmbeddingGenerator<string, Embedding<float>>
    {
        public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
            IEnumerable<string> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new HttpRequestException("the embedding model is down");

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }

    private async Task<AgentApiHost> StartAsync(bool ledgerUnreadable = false, bool childInHousehold = false, IPermittedVersionSource? sourceAccess = null, ISourceVersions? sourceVersions = null)
    {
        var ledger = await KnowledgeLedgerSupport.CreateLedgerDatabaseAsync(database.ConnectionString);
        return await StartAsync(ledger, ledgerUnreadable, childInHousehold, sourceAccess, sourceVersions);
    }

    private async Task<AgentApiHost> StartAsync(string ledger, bool ledgerUnreadable, bool childInHousehold = false, IPermittedVersionSource? sourceAccess = null, ISourceVersions? sourceVersions = null) => await AgentApiHost.StartAsync(
        database,
        settings: new Dictionary<string, string?> { ["Tests:ChildInHousehold"] = childInHousehold.ToString(), ["Platform:Operators:UserIds:1"] = AgentApiHost.Alice.ToString() },
        configureServices: services =>
        {
            var configuration = KnowledgeLedgerSupport.Configuration(database.ConnectionString, ledger);
            KnowledgeLedgerSupport.AddLedger(services, configuration);
            services.AddKnowledgeModule(configuration);
            if (sourceAccess is not null) services.AddSingleton(sourceAccess);
            if ((sourceVersions ?? sourceAccess as ISourceVersions) is { } versions) services.AddSingleton(versions);
            if (ledgerUnreadable) services.Replace(ServiceDescriptor.Scoped<DomusMind.Modules.Removals.Contracts.IRemovalLedger, UnreadableLedger>());
            services.Replace(ServiceDescriptor.Scoped<IEmbeddingGenerator<string, Embedding<float>>, BrokenEmbeddings>());
        },
        configureApp: async app =>
        {
            app.MapKnowledgeEndpoints();
            await KnowledgeLedgerSupport.MigrateAsync(app.Services);
            await KnowledgeModule.MigrateKnowledgeAsync(app.Services, CancellationToken.None);
        });

    private sealed record Session(string Token, string Actor);

    private static async Task<Session> NewSessionAsync(AgentApiHost host, Guid member, string text)
    {
        await host.PostRequestAsync(member, text);
        var claim = (await host.ClaimAsync())!;
        return new Session(claim.WorkToken, MemoryActors.Session(claim.Item.Id));
    }

    private static HttpRequestMessage Agent(AgentApiHost host, HttpMethod method, string uri, Session session, object? body = null) =>
        host.WithBearer(method, uri, session.Token, body);

    private static RecordMemoryRequest Record(string type, string audience, string body) =>
        new(type, audience, body, DateTimeOffset.UtcNow.AddDays(30), null);

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    [Fact]
    public async Task Memory_and_handoff_reads_and_writes_answer_503_while_the_removal_ledger_is_unreadable()
    {
        await using var host = await StartAsync(ledgerUnreadable: true);
        var session = await NewSessionAsync(host, AgentApiHost.Alice, "Compare the boiler quotes.");

        var list = await host.Client.SendAsync(Agent(host, HttpMethod.Get, AgentMemory, session));
        var web = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, WebMemory, AgentApiHost.Alice));
        var handoff = await host.Client.SendAsync(Agent(host, HttpMethod.Get, $"{AgentHandoffs}/{Guid.NewGuid()}", session));

        list.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        web.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        handoff.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);

        var id = Guid.NewGuid();
        var writes = new[]
        {
            Agent(host, HttpMethod.Post, AgentMemory, session, Record(MemoryTypes.Result, "household", "Quote is 420 euros.")),
            Agent(host, HttpMethod.Put, $"{AgentMemory}/{id}", session, new EditMemoryRequest("Quote is 410 euros.")),
            Agent(host, HttpMethod.Delete, $"{AgentMemory}/{id}", session),
            host.AsMember(HttpMethod.Delete, $"{WebMemory}/{id}", AgentApiHost.Alice),
            Agent(host, HttpMethod.Post, AgentHandoffs, session, new SealHandoffRequest(session.Actor, "Check the warranty.", [id])),
            Agent(host, HttpMethod.Put, $"{AgentHandoffs}/{id}", session, new CorrectHandoffRequest("Check the warranty.", [id])),
        };
        foreach (var write in writes)
        {
            (await host.Client.SendAsync(write)).StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable, $"{write.Method} {write.RequestUri}");
        }
    }

    [Fact]
    public async Task The_agent_routes_need_a_live_work_token()
    {
        await using var host = await StartAsync();

        var none = await host.Client.PostAsJsonAsync(AgentMemory, Record(MemoryTypes.Result, "household", "Quote is 420 euros."));
        var web = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, AgentMemory, AgentApiHost.Alice));
        var client = await host.Client.SendAsync(host.WithBearer(HttpMethod.Get, AgentMemory, await host.ClientTokenAsync()));

        none.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        web.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        client.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task A_session_records_and_lists_memory_without_a_model()
    {
        await using var host = await StartAsync();
        var session = await NewSessionAsync(host, AgentApiHost.Alice, "Compare the boiler quotes.");

        var recorded = await ReadAsync<MemoryView>(await host.Client.SendAsync(Agent(host, HttpMethod.Post, AgentMemory, session, Record(MemoryTypes.Result, "household", "Quote is 420 euros."))));
        var listed = await ReadAsync<List<MemoryView>>(await host.Client.SendAsync(Agent(host, HttpMethod.Get, AgentMemory, session)));
        var read = await ReadAsync<MemoryView>(await host.Client.SendAsync(Agent(host, HttpMethod.Get, $"{AgentMemory}/{recorded.Id}", session)));

        recorded.Should().BeEquivalentTo(new { Owner = session.Actor, State = MemoryEntryStates.Proposal });
        listed.Select(e => e.Id).Should().Contain(recorded.Id, "the database is shared by the tests of this class");
        listed.Should().OnlyContain(e => e.Audience == MemoryActors.Household || e.Owner == session.Actor);
        read.Body.Should().Be("Quote is 420 euros.");
    }

    [Fact]
    public async Task An_invalid_entry_is_a_validation_error_with_a_code()
    {
        await using var host = await StartAsync();
        var session = await NewSessionAsync(host, AgentApiHost.Alice, "Compare the boiler quotes.");

        var response = await host.Client.SendAsync(Agent(host, HttpMethod.Post, AgentMemory, session, Record("memo", "household", "text")));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("memory.type_unknown");
    }

    [Fact]
    public async Task A_member_sees_household_memory_but_not_a_sessions_private_note()
    {
        await using var host = await StartAsync();
        var session = await NewSessionAsync(host, AgentApiHost.Alice, "Compare the boiler quotes.");
        await host.Client.SendAsync(Agent(host, HttpMethod.Post, AgentMemory, session, Record(MemoryTypes.Result, "household", "Visible quote is 420 euros.")));
        await host.Client.SendAsync(Agent(host, HttpMethod.Post, AgentMemory, session, Record(MemoryTypes.PrivateNote, session.Actor, "Hidden scratch work.")));

        var listed = await ReadAsync<List<MemoryView>>(await host.Client.SendAsync(host.AsMember(HttpMethod.Get, WebMemory, AgentApiHost.Brian)));

        listed.Should().Contain(e => e.Body == "Visible quote is 420 euros.");
        listed.Should().NotContain(e => e.Type == MemoryTypes.PrivateNote);
    }

    [Fact]
    public async Task Only_a_member_with_authority_accepts_an_exact_version_and_an_agent_cannot()
    {
        await using var host = await StartAsync(childInHousehold: true);
        var session = await NewSessionAsync(host, AgentApiHost.Alice, "Compare the boiler quotes.");
        var proposal = await ReadAsync<MemoryView>(await host.Client.SendAsync(Agent(host, HttpMethod.Post, AgentMemory, session, Record(MemoryTypes.Decision, "household", "Book supplier two."))));
        var accept = new AcceptMemoryRequest(proposal.Version);

        var byAgent = await host.Client.SendAsync(Agent(host, HttpMethod.Post, $"{WebMemory}/{proposal.Id}/accept", session, accept));
        var byChild = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, $"{WebMemory}/{proposal.Id}/accept", AgentApiHost.Carol, accept));
        var stale = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, $"{WebMemory}/{proposal.Id}/accept", AgentApiHost.Alice, new AcceptMemoryRequest(proposal.Version + 1)));
        var byAlice = await ReadAsync<MemoryView>(await host.Client.SendAsync(host.AsMember(HttpMethod.Post, $"{WebMemory}/{proposal.Id}/accept", AgentApiHost.Alice, accept)));

        byAgent.StatusCode.Should().BeOneOf(HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden);
        byChild.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        stale.StatusCode.Should().Be(HttpStatusCode.Conflict);
        byAlice.Should().BeEquivalentTo(new { State = MemoryEntryStates.Accepted, AcceptedBy = MemoryActors.Member(AgentApiHost.Alice) });
    }

    [Fact]
    public async Task A_member_withdraws_memory_and_it_is_gone()
    {
        await using var host = await StartAsync();
        var session = await NewSessionAsync(host, AgentApiHost.Alice, "Compare the boiler quotes.");
        var entry = await ReadAsync<MemoryView>(await host.Client.SendAsync(Agent(host, HttpMethod.Post, AgentMemory, session, Record(MemoryTypes.SessionContext, "household", "Context."))));

        var withdraw = await host.Client.SendAsync(host.AsMember(HttpMethod.Delete, $"{WebMemory}/{entry.Id}", AgentApiHost.Brian));
        var read = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, $"{WebMemory}/{entry.Id}", AgentApiHost.Brian));

        withdraw.StatusCode.Should().Be(HttpStatusCode.NoContent);
        read.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Two_sessions_exchange_a_handoff_and_acknowledging_approves_nothing()
    {
        await using var host = await StartAsync();
        var a = await NewSessionAsync(host, AgentApiHost.Alice, "Compare the boiler quotes.");
        var b = await NewSessionAsync(host, AgentApiHost.Alice, "Check the warranty terms.");
        var result = await ReadAsync<MemoryView>(await host.Client.SendAsync(Agent(host, HttpMethod.Post, AgentMemory, a, Record(MemoryTypes.Result, b.Actor, "Supplier two is 60 euros cheaper."))));
        await host.Client.SendAsync(Agent(host, HttpMethod.Post, AgentMemory, a, Record(MemoryTypes.PrivateNote, a.Actor, "Scratch work of A.")));

        var sealedHandoff = await ReadAsync<HandoffSealed>(await host.Client.SendAsync(
            Agent(host, HttpMethod.Post, AgentHandoffs, a, new SealHandoffRequest(b.Actor, "Check the warranty of supplier two.", [result.Id]))));
        var opening = await ReadAsync<HandoffOpening>(await host.Client.SendAsync(Agent(host, HttpMethod.Get, $"{AgentHandoffs}/{sealedHandoff.Id}", b)));
        var ack = await host.Client.SendAsync(Agent(host, HttpMethod.Post, $"{AgentHandoffs}/{sealedHandoff.Id}/acknowledge", b, new AcknowledgeHandoffRequest(opening.Version)));
        var after = await ReadAsync<MemoryView>(await host.Client.SendAsync(Agent(host, HttpMethod.Get, $"{AgentMemory}/{result.Id}", b)));
        var thirdParty = await host.Client.SendAsync(Agent(host, HttpMethod.Get, $"{AgentHandoffs}/{sealedHandoff.Id}", a));

        opening.Should().BeEquivalentTo(new { Complete = true, Sender = a.Actor, Version = 1 });
        opening.Entries.Should().ContainSingle().Which.Id.Should().Be(result.Id);
        ack.StatusCode.Should().Be(HttpStatusCode.NoContent);
        after.State.Should().Be(MemoryEntryStates.Proposal);
        thirdParty.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_handoff_naming_an_unreadable_entry_is_refused_at_sealing_and_a_corrected_one_is_a_new_version()
    {
        await using var host = await StartAsync();
        var a = await NewSessionAsync(host, AgentApiHost.Alice, "Compare the boiler quotes.");
        var b = await NewSessionAsync(host, AgentApiHost.Alice, "Check the warranty terms.");
        var first = await ReadAsync<MemoryView>(await host.Client.SendAsync(Agent(host, HttpMethod.Post, AgentMemory, a, Record(MemoryTypes.SessionContext, "household", "First context."))));
        var second = await ReadAsync<MemoryView>(await host.Client.SendAsync(Agent(host, HttpMethod.Post, AgentMemory, a, Record(MemoryTypes.SessionContext, "household", "Corrected context."))));
        var bNote = await ReadAsync<MemoryView>(await host.Client.SendAsync(Agent(host, HttpMethod.Post, AgentMemory, b, Record(MemoryTypes.PrivateNote, b.Actor, "B only."))));

        var refused = await host.Client.SendAsync(Agent(host, HttpMethod.Post, AgentHandoffs, a, new SealHandoffRequest(b.Actor, "Continue.", [bNote.Id])));
        var sealedHandoff = await ReadAsync<HandoffSealed>(await host.Client.SendAsync(Agent(host, HttpMethod.Post, AgentHandoffs, a, new SealHandoffRequest(b.Actor, "Continue.", [first.Id]))));
        var corrected = await ReadAsync<HandoffSealed>(await host.Client.SendAsync(Agent(host, HttpMethod.Put, $"{AgentHandoffs}/{sealedHandoff.Id}", a, new CorrectHandoffRequest("Continue with the corrected context.", [second.Id]))));
        var stale = await host.Client.SendAsync(Agent(host, HttpMethod.Post, $"{AgentHandoffs}/{sealedHandoff.Id}/acknowledge", b, new AcknowledgeHandoffRequest(1)));

        refused.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        corrected.Version.Should().Be(2);
        stale.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task An_unknown_handoff_is_not_found()
    {
        await using var host = await StartAsync();
        var a = await NewSessionAsync(host, AgentApiHost.Alice, "Compare the boiler quotes.");

        var response = await host.Client.SendAsync(Agent(host, HttpMethod.Get, $"{AgentHandoffs}/{Guid.NewGuid()}", a));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
