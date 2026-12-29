using System.Net;
using System.Net.Http.Json;
using DomusMind.Api.Tests.Platform;
using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Domain;
using DomusMind.Modules.Knowledge.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using FluentAssertions;
using FluentAssertions.Execution;

namespace DomusMind.Api.Tests.Knowledge;

public sealed partial class KnowledgeMemoryEndpointTests
{
    [Fact]
    public async Task A_member_of_another_household_cannot_read_or_withdraw_household_memory()
    {
        await using var host = await StartAsync();
        var session = await NewSessionAsync(host, AgentApiHost.Alice, "Compare synthetic quotes.");
        var entry = await ReadAsync<MemoryView>(await host.Client.SendAsync(Agent(host, HttpMethod.Post, AgentMemory, session, Record(MemoryTypes.Result, "household", "Synthetic result."))));

        var list = await ReadAsync<List<MemoryView>>(await host.Client.SendAsync(host.AsMember(HttpMethod.Get, WebMemory, AgentApiHost.Carol)));
        var read = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, $"{WebMemory}/{entry.Id}", AgentApiHost.Carol));
        var withdraw = await host.Client.SendAsync(host.AsMember(HttpMethod.Delete, $"{WebMemory}/{entry.Id}", AgentApiHost.Carol));

        var retained = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, $"{WebMemory}/{entry.Id}", AgentApiHost.Alice));

        using var assertions = new AssertionScope();
        list.Should().NotContain(e => e.Id == entry.Id);
        read.StatusCode.Should().Be(HttpStatusCode.NotFound);
        withdraw.StatusCode.Should().Be(HttpStatusCode.NotFound);
        retained.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task A_child_can_read_but_cannot_accept_or_withdraw_shared_memory()
    {
        await using var host = await StartAsync(childInHousehold: true);
        var session = await NewSessionAsync(host, AgentApiHost.Alice, "Compare synthetic quotes.");
        var entry = await ReadAsync<MemoryView>(await host.Client.SendAsync(Agent(host, HttpMethod.Post, AgentMemory, session,
            Record(MemoryTypes.Result, MemoryActors.Household, "Synthetic proposal."))));
        var path = $"{WebMemory}/{entry.Id}";

        var before = await ReadAsync<MemoryView>(await host.Client.SendAsync(host.AsMember(HttpMethod.Get, path, AgentApiHost.Carol)));
        var accept = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, $"{path}/accept", AgentApiHost.Carol, new AcceptMemoryRequest(entry.Version)));
        var withdraw = await host.Client.SendAsync(host.AsMember(HttpMethod.Delete, path, AgentApiHost.Carol));
        var after = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, path, AgentApiHost.Carol));

        using var assertions = new AssertionScope();
        before.Id.Should().Be(entry.Id);
        accept.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        withdraw.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        after.StatusCode.Should().Be(HttpStatusCode.OK);
        if (after.IsSuccessStatusCode)
        {
            var remaining = await after.Content.ReadFromJsonAsync<MemoryView>();
            remaining.Should().BeEquivalentTo(new { entry.Version, State = MemoryEntryStates.Proposal });
        }
    }

    [Fact]
    public async Task Document_memory_is_hidden_without_access_and_after_revocation_during_read()
    {
        var access = new DocumentPermission();
        await using var host = await StartAsync(sourceAccess: access);
        var id = MemoryEntryId.New();
        await using (var scope = host.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<KnowledgeDbContext>();
            db.MemoryEntries.Add(new MemoryEntry
            {
                Id = id, HouseholdId = AgentApiHost.Household, Owner = MemoryActors.Member(AgentApiHost.Alice),
                Type = MemoryTypes.Result, Audience = MemoryActors.Household,
                State = MemoryEntryStates.Accepted, Version = 1,
                SourceModule = access.OwningModule, SourceRecordId = "synthetic-doc", SourceVersion = "1",
                Body = "Synthetic content.", CreatedAt = DateTimeOffset.UtcNow, ExpiresAt = DateTimeOffset.UtcNow.AddDays(1),
            });
            await db.SaveChangesAsync();
        }

        var path = $"{WebMemory}/{id.Value}";
        var deniedList = await ReadAsync<List<MemoryView>>(await host.Client.SendAsync(host.AsMember(HttpMethod.Get, WebMemory, AgentApiHost.Brian)));
        var denied = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, path, AgentApiHost.Brian));
        var permitted = await ReadAsync<MemoryView>(await host.Client.SendAsync(host.AsMember(HttpMethod.Get, path, AgentApiHost.Alice)));
        var revoked = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, path, AgentApiHost.Alice));

        deniedList.Should().NotContain(e => e.Id == id.Value);
        permitted.Body.Should().Be("Synthetic content.");
        denied.StatusCode.Should().Be(HttpStatusCode.NotFound);
        revoked.StatusCode.Should().Be(HttpStatusCode.NotFound);
        access.ChecksForAlice.Should().Be(4);
    }

    private sealed class DocumentPermission : IPermittedVersionSource, ISourceVersions
    {
        public string OwningModule => "documents";
        public int ChecksForAlice { get; private set; }

        public Task<string?> CurrentVersionAsync(string recordId, CancellationToken cancellationToken) => Task.FromResult<string?>("1");

        public Task<IReadOnlyList<PermittedVersion>> PermittedVersionsAsync(KnowledgeCaller caller, CancellationToken cancellationToken)
        {
            IReadOnlyList<PermittedVersion> approved = caller.UserId == AgentApiHost.Alice && ++ChecksForAlice <= 3
                ? [new(OwningModule, "synthetic-doc", "1")]
                : [];
            return Task.FromResult(approved);
        }
    }
}
