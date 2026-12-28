using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Operation;

/// <summary>Claim and lease: a request is handed out only while its grant is usable; an expired lease never re-runs an action (BR-MACHINE-CHANGES).</summary>
public sealed class ClaimTests
{
    [Fact]
    public async Task Claim_returns_the_queued_requests_of_that_node_with_a_lease()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var a = await fixture.EnrolledAsync("node-a", OperationFixture.FingerprintA);
        var b = await fixture.EnrolledAsync("node-b", OperationFixture.FingerprintB);
        await fixture.GrantAsync(a, NodeCatalogue.ServiceState);
        await fixture.GrantAsync(b, NodeCatalogue.Uptime);
        var forA = await fixture.QueueReadingAsync(a, NodeCatalogue.ServiceState, new() { ["unit"] = "example.service" });
        await fixture.QueueReadingAsync(b, NodeCatalogue.Uptime);

        var claimed = await fixture.ClaimAsync(a);

        var request = claimed.Should().ContainSingle().Subject;
        request.RequestId.Should().Be(forA.ToString());
        request.CapabilityId.Should().Be(NodeCatalogue.ServiceState);
        request.Arguments.Should().Equal(new Dictionary<string, string> { ["unit"] = "example.service" });
        request.IdempotencyKey.Should().NotBeNullOrWhiteSpace();
        var row = await fixture.Fresh().Requests.SingleAsync(r => r.Id == forA);
        row.State.Should().Be(RequestState.Claimed);
        row.ClaimedAt.Should().Be(fixture.Time.GetUtcNow());
        row.LeaseUntil.Should().Be(fixture.Time.GetUtcNow() + fixture.Options.Value.LeaseDuration);
    }

    [Fact]
    public async Task A_claimed_request_is_not_handed_out_again_while_its_lease_is_live()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.Uptime);
        await fixture.QueueReadingAsync(node);
        await fixture.ClaimAsync(node);

        (await fixture.ClaimAsync(node)).Should().BeEmpty();
    }

    [Fact]
    public async Task Claiming_records_that_the_node_was_seen()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        fixture.Time.Advance(TimeSpan.FromMinutes(3));

        await fixture.ClaimAsync(node);

        (await fixture.Fresh().Nodes.SingleAsync()).LastSeenAt.Should().Be(fixture.Time.GetUtcNow());
    }

    [Fact]
    public async Task A_grant_revoked_while_the_request_waits_means_the_node_cannot_claim_it()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.Uptime);
        var id = await fixture.QueueReadingAsync(node);
        await new RevokeCapability.Handler(fixture.Db).Handle(new RevokeCapability.Command(node, NodeCatalogue.Uptime), CancellationToken.None);

        (await fixture.ClaimAsync(node)).Should().BeEmpty();

        var row = await fixture.Fresh().Requests.SingleAsync(r => r.Id == id);
        row.State.Should().Be(RequestState.Cancelled);
        row.LeaseUntil.Should().BeNull();
    }

    [Fact]
    public async Task A_definition_change_after_queueing_means_the_node_cannot_claim_the_request()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.Uptime);
        await fixture.QueueReadingAsync(node);
        var capability = await fixture.Db.Capabilities.SingleAsync(c => c.Id == NodeCatalogue.Uptime);
        capability.DefinitionHash = new string('9', 64);
        await fixture.Db.SaveChangesAsync();

        (await fixture.ClaimAsync(node)).Should().BeEmpty();
    }

    [Fact]
    public async Task A_disabled_node_claims_nothing_and_its_request_stays_unclaimed()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.Uptime);
        var id = await fixture.QueueReadingAsync(node);
        await new DisableNode.Handler(fixture.Db).Handle(new DisableNode.Command(node), CancellationToken.None);

        (await fixture.ClaimAsync(node)).Should().BeEmpty();

        (await fixture.Fresh().Requests.SingleAsync(r => r.Id == id)).State.Should().Be(RequestState.Queued);
    }

    [Fact]
    public async Task An_expired_reading_lease_returns_the_request_to_the_queue()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.Uptime);
        var id = await fixture.QueueReadingAsync(node);
        await fixture.ClaimAsync(node);
        fixture.Time.Advance(fixture.Options.Value.LeaseDuration + TimeSpan.FromSeconds(1));

        await LeaseExpiry.SweepAsync(fixture.Db, fixture.Time.GetUtcNow(), CancellationToken.None);

        var row = await fixture.Fresh().Requests.SingleAsync(r => r.Id == id);
        row.State.Should().Be(RequestState.Queued);
        row.LeaseUntil.Should().BeNull();
        (await fixture.ClaimAsync(node)).Should().ContainSingle().Which.RequestId.Should().Be(id.ToString());
    }

    [Fact]
    public async Task An_expired_action_lease_becomes_unknown_and_is_never_handed_out_again()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.RestartService);
        var id = await fixture.InsertActionRequestAsync(node);
        (await fixture.ClaimAsync(node)).Should().ContainSingle();
        fixture.Time.Advance(fixture.Options.Value.LeaseDuration + TimeSpan.FromSeconds(1));

        (await fixture.ClaimAsync(node)).Should().BeEmpty("claiming sweeps expired leases and an action is never run twice");

        var row = await fixture.Fresh().Requests.SingleAsync(r => r.Id == id);
        row.State.Should().Be(RequestState.Expired);
        row.Outcome.Should().Be("Unknown");
    }

    [Fact]
    public async Task A_live_lease_is_untouched_by_the_sweep()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.Uptime);
        var id = await fixture.QueueReadingAsync(node);
        await fixture.ClaimAsync(node);
        fixture.Time.Advance(fixture.Options.Value.LeaseDuration - TimeSpan.FromSeconds(1));

        await LeaseExpiry.SweepAsync(fixture.Db, fixture.Time.GetUtcNow(), CancellationToken.None);

        (await fixture.Fresh().Requests.SingleAsync(r => r.Id == id)).State.Should().Be(RequestState.Claimed);
    }
}
