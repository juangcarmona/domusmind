using System.Net;
using System.Net.Http.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Api.Tests.Platform;
using DomusMind.Modules.Knowledge;
using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Knowledge.RememberedFacts;
using DomusMind.Modules.Operation.Contracts;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Knowledge;

public sealed class RememberedHomeReferenceEndpointTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private const string AgentPath = "/api/agent/knowledge/home-reference";
    private const string WebPath = "/api/knowledge/home-references";
    private const string Statement = "Remember that the boiler is the one in Paracuellos.";

    [Fact]
    public async Task Private_references_are_not_visible_or_removable_by_other_members_or_the_other_household()
    {
        await using var core = await StartAsync();
        var owner = await NewClaimAsync(core, AgentApiHost.Alice, Statement);
        (await CallAsync(core, owner.WorkToken, HttpMethod.Post)).Status.Should().Be("remembered");
        (await CallAsync(core, owner.WorkToken, HttpMethod.Get)).Home.Should().Be("Paracuellos");
        (await ViewAsync(core, AgentApiHost.Alice)).Should().ContainSingle(entry => entry.Id == owner.Item.Id);

        foreach (var other in new[] { AgentApiHost.Brian, AgentApiHost.Carol })
        {
            (await ViewAsync(core, other)).Should().BeEmpty();
            using var forbidden = await core.Client.SendAsync(core.AsMember(HttpMethod.Delete,
                $"{WebPath}/{owner.Item.Id:D}", other));
            forbidden.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        var otherAgent = await NewClaimAsync(core, AgentApiHost.Brian, "How is the boiler?");
        (await CallAsync(core, otherAgent.WorkToken, HttpMethod.Get)).Status.Should().Be("missing");
        (await CallAsync(core, otherAgent.WorkToken, HttpMethod.Post)).Status.Should().Be("explicit_statement_required");

        using var plainSession = await core.Client.SendAsync(core.AsMember(HttpMethod.Get, AgentPath, AgentApiHost.Alice));
        plainSession.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var otherTool = await NewClaimAsync(core, AgentApiHost.Alice, "What is in the papers?", agent: "beaver");
        using var outsideGrant = await core.Client.SendAsync(core.WithBearer(HttpMethod.Get, AgentPath, otherTool.WorkToken));
        outsideGrant.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task An_old_reference_requires_confirmation_and_a_restored_withdrawn_fact_stays_hidden()
    {
        await using var core = await StartAsync(fakeClock: true);
        var owner = await NewClaimAsync(core, AgentApiHost.Alice, Statement);
        (await CallAsync(core, owner.WorkToken, HttpMethod.Post)).Status.Should().Be("remembered");
        var factId = owner.Item.Id;
        RememberedHomeReference backup;
        await using (var scope = core.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<KnowledgeDbContext>();
            backup = await db.Set<RememberedHomeReference>().AsNoTracking().SingleAsync(fact => fact.Id == factId);
            await db.Set<RememberedHomeReference>().Where(fact => fact.Id == factId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(fact => fact.ConfirmedAt, backup.ConfirmedAt.AddYears(-1)));
        }

        var stale = await CallAsync(core, owner.WorkToken, HttpMethod.Get);
        stale.Status.Should().Be("confirmation_required");
        stale.ReferenceId.Should().BeNull();
        var renewed = await NewClaimAsync(core, AgentApiHost.Alice, Statement);
        (await CallAsync(core, renewed.WorkToken, HttpMethod.Post)).Status.Should().Be("remembered");
        (await CallAsync(core, renewed.WorkToken, HttpMethod.Get)).Status.Should().Be("found");

        using var removed = await core.Client.SendAsync(core.AsMember(HttpMethod.Delete, $"{WebPath}/{factId:D}", AgentApiHost.Alice));
        removed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await using (var scope = core.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<KnowledgeDbContext>();
            db.Set<RememberedHomeReference>().Add(backup);
            await db.SaveChangesAsync();
        }
        (await ViewAsync(core, AgentApiHost.Alice)).Should().BeEmpty();
        (await CallAsync(core, owner.WorkToken, HttpMethod.Get)).Status.Should().Be("missing");
        (await CallAsync(core, owner.WorkToken, HttpMethod.Post)).Status.Should().Be("withdrawn");
    }

    private async Task<AgentApiHost> StartAsync(bool fakeClock = false)
    {
        var ledger = await KnowledgeLedgerSupport.CreateLedgerDatabaseAsync(database.ConnectionString);
        return await AgentApiHost.StartAsync(database, fakeClock: fakeClock,
            configureServices: services =>
            {
                var configuration = KnowledgeLedgerSupport.Configuration(database.ConnectionString, ledger);
                KnowledgeLedgerSupport.AddLedger(services, configuration);
                services.AddKnowledgeModule(configuration);
                services.AddSingleton<IHomeReferenceTargets, FixtureCatalogue>();
            },
            configureApp: async app =>
            {
                app.MapKnowledgeEndpoints();
                await KnowledgeLedgerSupport.MigrateAsync(app.Services);
                await KnowledgeModule.MigrateKnowledgeAsync(app.Services, CancellationToken.None);
                await using var scope = app.Services.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<KnowledgeDbContext>()
                    .Set<RememberedHomeReference>().ExecuteDeleteAsync();
            });
    }

    private static async Task<ClaimWorkResponse> NewClaimAsync(AgentApiHost core, Guid account, string text, string agent = "gecko")
    {
        using var posted = await core.Client.SendAsync(core.AsMember(HttpMethod.Post, "/api/agent-requests", account, new { agent, text }));
        posted.StatusCode.Should().Be(HttpStatusCode.Accepted, await posted.Content.ReadAsStringAsync());
        return (await core.ClaimAsync())!;
    }

    private static async Task<HomeReferenceToolResponse> CallAsync(AgentApiHost core, string token, HttpMethod method)
    {
        using var response = await core.Client.SendAsync(core.WithBearer(method, AgentPath, token));
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<HomeReferenceToolResponse>())!;
    }

    private static async Task<RememberedHomeReferenceView[]> ViewAsync(AgentApiHost core, Guid account)
    {
        using var response = await core.Client.SendAsync(core.AsMember(HttpMethod.Get, WebPath, account));
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<RememberedHomeReferenceView[]>())!;
    }

    private sealed class FixtureCatalogue : IHomeReferenceTargets
    {
        private static readonly HomeReferenceTarget Target = new(Guid.NewGuid(), "Paracuellos", "sensor.fixture_boiler");

        public Task<HomeReferenceTarget?> FindUniqueAsync(Guid family, Guid account, string kind, string home, CancellationToken ct) =>
            Task.FromResult<HomeReferenceTarget?>(home == Target.Home && family == AgentApiHost.Household ? Target : null);

        public Task<HomeReferenceTarget?> FindCurrentAsync(Guid family, Guid account, Guid connection, string entityId, string kind, CancellationToken ct) =>
            Task.FromResult<HomeReferenceTarget?>(connection == Target.ConnectionId && entityId == Target.EntityId
                && family == AgentApiHost.Household ? Target : null);
    }
}
