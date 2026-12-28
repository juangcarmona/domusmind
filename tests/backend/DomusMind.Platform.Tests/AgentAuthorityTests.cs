using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Requests;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Platform.Tests;

/// <summary>
/// ADR-0022 decision 3: the core derives the agent, the member, the grant and the tools from the stored item on every
/// call. A lease that ran out, a generation that changed or an agent outside the catalogue never yields a principal.
/// </summary>
[Collection(PlatformCollection.Name)]
public sealed class AgentAuthorityTests(PlatformDatabase database)
{
    private static readonly Guid Alice = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static string Payload(Guid? member = null) =>
        $$"""{"text":"Plan the week","requestedBy":"{{member ?? Alice}}","familyId":"aaaaaaaa-0000-0000-0000-000000000001"}""";

    private static async Task<AgentDerivation> DeriveAsync(PlatformHarness host, Guid item, int generation)
    {
        using var scope = host.Scope();
        return await scope.ServiceProvider.GetRequiredService<IAgentAuthority>()
            .DeriveAsync(new WorkTokenSubject(item, generation), CancellationToken.None);
    }

    [Fact]
    public async Task A_live_claim_yields_the_stored_agent_the_requester_and_the_catalogue_tools()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        await host.EnqueueAsync(payload: Payload());
        var lease = (await host.ClaimAsync())!;

        var derived = await DeriveAsync(host, lease.Id.Value, lease.Generation);

        derived.Refusal.Should().BeNull();
        var principal = derived.Principal!;
        principal.Agent.Should().Be("owl");
        principal.MemberId.Should().Be(Alice);
        principal.Grant.MemberId.Should().Be(Alice);
        principal.Grant.RootId.Should().Be(lease.Id.Value);
        principal.Tools.Should().BeEquivalentTo(ToolNames.AskSpecialist, ToolNames.ReadSpecialistResult, ToolNames.ReadHome, ToolNames.OfferHomeAction);
        principal.MayUse(ToolNames.AskSpecialist).Should().BeTrue();
    }

    [Fact]
    public async Task Beaver_gets_the_knowledge_search_and_nothing_else()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        await host.EnqueueAsync(payload: Payload(), agent: "beaver");
        var lease = (await host.ClaimAsync())!;

        var principal = (await DeriveAsync(host, lease.Id.Value, lease.Generation)).Principal!;

        principal.Tools.Should().BeEquivalentTo(ToolNames.SearchKnowledge);
    }

    [Fact]
    public async Task A_tool_outside_the_allowlist_and_a_tool_that_does_not_exist_answer_the_same()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        await host.EnqueueAsync(payload: Payload());
        var lease = (await host.ClaimAsync())!;
        var principal = (await DeriveAsync(host, lease.Id.Value, lease.Generation)).Principal!;

        principal.MayUse(ToolNames.SearchKnowledge).Should().BeFalse("it exists, but not for owl");
        principal.MayUse("delete_everything").Should().BeFalse();
    }

    [Fact]
    public async Task An_expired_lease_with_the_matching_generation_is_refused()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        await host.EnqueueAsync(deadlineIn: TimeSpan.FromHours(1), payload: Payload());
        var lease = (await host.ClaimAsync())!;

        host.Fake!.Advance(host.Options.LeaseDuration + TimeSpan.FromSeconds(1));
        var derived = await DeriveAsync(host, lease.Id.Value, lease.Generation);

        derived.Principal.Should().BeNull();
        derived.Refusal.Should().Be(AgentRefusal.Conflict);
    }

    [Fact]
    public async Task A_claim_the_reaper_already_returned_to_the_queue_is_refused_with_its_old_generation()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        await host.EnqueueAsync(deadlineIn: TimeSpan.FromHours(1), payload: Payload());
        var lease = (await host.ClaimAsync())!;

        host.Fake!.Advance(host.Options.LeaseDuration + TimeSpan.FromSeconds(1));
        (await host.ReapAsync()).Requeued.Should().Be(1);
        var derived = await DeriveAsync(host, lease.Id.Value, lease.Generation);

        derived.Refusal.Should().Be(AgentRefusal.Conflict);
    }

    [Fact]
    public async Task A_changed_generation_is_refused()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        await host.EnqueueAsync(payload: Payload());
        var lease = (await host.ClaimAsync())!;

        var derived = await DeriveAsync(host, lease.Id.Value, lease.Generation + 1);

        derived.Refusal.Should().Be(AgentRefusal.Conflict);
    }

    [Fact]
    public async Task An_agent_name_outside_the_catalogue_is_refused()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        await host.EnqueueAsync(payload: Payload(), agent: "gandalf");
        var lease = (await host.ClaimAsync())!;

        var derived = await DeriveAsync(host, lease.Id.Value, lease.Generation);

        derived.Refusal.Should().Be(AgentRefusal.Forbidden);
    }

    [Fact]
    public async Task An_item_without_a_requester_is_refused_and_a_missing_item_is_not_found()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        await host.EnqueueAsync();
        var lease = (await host.ClaimAsync())!;

        (await DeriveAsync(host, lease.Id.Value, lease.Generation)).Refusal.Should().Be(AgentRefusal.Forbidden);
        (await DeriveAsync(host, Guid.NewGuid(), 1)).Refusal.Should().Be(AgentRefusal.NotFound);
    }

    [Fact]
    public async Task No_work_token_subject_is_unauthorized()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        using var scope = host.Scope();

        var derived = await scope.ServiceProvider.GetRequiredService<IAgentAuthority>().DeriveAsync(null, CancellationToken.None);

        derived.Refusal.Should().Be(AgentRefusal.Unauthorized);
    }

    [Fact]
    public async Task The_request_grant_belongs_to_the_member_who_made_the_request()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        await host.EnqueueAsync(payload: Payload());
        var lease = (await host.ClaimAsync())!;
        using var scope = host.Scope();
        var grants = scope.ServiceProvider.GetRequiredService<IAgentGrants>();

        (await grants.GrantForAsync(lease.Id.Value, Alice, CancellationToken.None)).Should().NotBeNull();
        (await grants.GrantForAsync(lease.Id.Value, Guid.NewGuid(), CancellationToken.None)).Should().BeNull();
        (await grants.GrantForAsync(Guid.NewGuid(), Alice, CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task A_live_conversation_claim_loses_its_grant_when_the_member_leaves_the_household()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var household = Guid.NewGuid();
        host.HouseholdAssignments[Alice] = household;
        await host.EnqueueAsync(payload: AgentRequestPayload.Create("Plan the week", Alice, household, conversationId: Guid.NewGuid()));
        var lease = (await host.ClaimAsync())!;

        (await DeriveAsync(host, lease.Id.Value, lease.Generation)).Principal.Should().NotBeNull();

        host.HouseholdAssignments.Remove(Alice);
        (await DeriveAsync(host, lease.Id.Value, lease.Generation)).Refusal.Should().Be(AgentRefusal.Forbidden);
    }
}
