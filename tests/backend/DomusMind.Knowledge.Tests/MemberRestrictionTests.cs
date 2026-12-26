using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Domain;
using DomusMind.Modules.Knowledge.Search;
using DomusMind.Modules.Removals.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace DomusMind.Knowledge.Tests;

/// <summary>
/// A member-scoped record of the removal ledger (restricted, revoked or lifted for one member, ADR-0027 amendment 1) denies one member
/// in the owning module. Knowledge never blocks the source for everyone because of it, and a derived read reaches only the versions
/// the owning module permits to the caller, so a restricted member gets no passage through knowledge search.
/// </summary>
[Collection(ServerCollection.Name)]
public sealed class MemberRestrictionTests(TestServer server)
{
    private static readonly KnowledgeCaller Restricted = new(Guid.Parse("22222222-2222-2222-2222-222222222222"));
    private static readonly KnowledgeCaller Reader = new(Guid.Parse("33333333-3333-3333-3333-333333333333"));

    private static async Task<RemovalWorld> WorldAsync(TestServer server)
    {
        var world = await RemovalWorld.CreateAsync(server);
        await world.IndexAsync("boiler-contract");
        await world.IndexAsync("garden-plan", text: "Tomatoes and basil go into the raised beds in May.");
        return world;
    }

    // The documents module as it answers once it has applied the ledger: a member it denies is not offered the version.
    private static ScopeResolver Resolver(params Guid[] deniedBoilerTo) => new(
        [new FakeVersionSource(RemovalWorld.Documents, caller => deniedBoilerTo.Contains(caller.UserId)
            ? [new(RemovalWorld.Documents, "garden-plan", "v1")]
            : [new(RemovalWorld.Documents, "boiler-contract", "v1"), new(RemovalWorld.Documents, "garden-plan", "v1")])],
        NullLogger<ScopeResolver>.Instance);

    private static async Task<SearchResult> SearchAsync(RemovalWorld world, ScopeResolver resolver, KnowledgeCaller caller)
    {
        using var scope = world.Provider.CreateScope();
        var permitted = await resolver.ResolveAsync(caller, CancellationToken.None);
        return await scope.ServiceProvider.GetRequiredService<KnowledgeSearch>().SearchAsync(permitted, "boiler service contract", 5, CancellationToken.None);
    }

    [Fact]
    public async Task A_restricted_member_gets_no_passage_of_the_document_while_another_member_still_does()
    {
        await using var world = await WorldAsync(server);
        await world.RemoveAsync("boiler-contract", RemovalReasons.Restricted, retired: false, memberId: Restricted.UserId.ToString("D"));
        await world.StartGuardAsync();
        var resolver = Resolver(Restricted.UserId);

        var denied = await SearchAsync(world, resolver, Restricted);
        var allowed = await SearchAsync(world, resolver, Reader);

        denied.ReadsOpen.Should().BeTrue();
        denied.Passages.Should().NotContain(p => p.SourceId == "boiler-contract");
        allowed.Passages.Should().Contain(p => p.SourceId == "boiler-contract");
    }

    [Theory]
    [InlineData(RemovalReasons.Restricted)]
    [InlineData(RemovalReasons.Revoked)]
    [InlineData(RemovalReasons.Lifted)]
    public async Task A_member_scoped_record_does_not_block_the_source_or_purge_derived_data_for_everybody(string reason)
    {
        await using var world = await WorldAsync(server);
        await world.RecordMemoryFromAsync("boiler-contract");
        await world.RemoveAsync("boiler-contract", reason, retired: false, memberId: Restricted.UserId.ToString("D"));

        await world.StartGuardAsync();

        (await world.StateOfAsync("boiler-contract")).Should().Be(KnowledgeSourceStates.Published);
        (await world.CountAsync("passages")).Should().Be(2);
        (await world.CountAsync("memory_entries", "source_record_id = 'boiler-contract'")).Should().Be(1);
    }

    [Fact]
    public async Task A_member_scoped_record_for_a_source_never_published_does_not_close_its_identity()
    {
        await using var world = await WorldAsync(server);
        await world.RemoveAsync("future-letter", RemovalReasons.Restricted, retired: false, memberId: Restricted.UserId.ToString("D"));

        await world.StartGuardAsync();

        (await world.CountAsync("sources", "source_id = 'future-letter'")).Should().Be(0);
    }
}
