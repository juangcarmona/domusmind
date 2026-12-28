using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Operation;

/// <summary>A reading is queued only when the node is enabled and the grant is usable; otherwise the node is never contacted.</summary>
public sealed class RequestQueueTests
{
    private static async Task ShouldRefuse(Func<Task> act, string code) =>
        (await act.Should().ThrowAsync<OperationException>()).Which.Code.Should().Be(code);

    [Fact]
    public async Task A_granted_reading_on_an_enabled_node_is_queued_with_an_idempotency_key()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.ServiceState);

        var id = await fixture.QueueReadingAsync(node, NodeCatalogue.ServiceState, new() { ["unit"] = "example.service" });

        var row = await fixture.Fresh().Requests.SingleAsync(r => r.Id == id);
        row.State.Should().Be(RequestState.Queued);
        row.CapabilityId.Should().Be(NodeCatalogue.ServiceState);
        row.ParametersJson.Should().Contain("example.service");
        row.IdempotencyKey.Should().NotBeNullOrWhiteSpace();
        row.RequestedBy.Should().Be("operator-agent");
        row.ConfirmationId.Should().BeNull();
        row.CreatedAt.Should().Be(fixture.Time.GetUtcNow());
    }

    [Fact]
    public async Task Each_request_gets_its_own_idempotency_key()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.Uptime);

        await fixture.QueueReadingAsync(node);
        await fixture.QueueReadingAsync(node);

        (await fixture.Fresh().Requests.Select(r => r.IdempotencyKey).Distinct().CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task Without_a_grant_nothing_is_queued()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();

        await ShouldRefuse(() => fixture.QueueReadingAsync(node), OperationCodes.GrantNotUsable);

        (await fixture.Fresh().Requests.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task A_revoked_grant_queues_nothing()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.Uptime);
        await new RevokeCapability.Handler(fixture.Db).Handle(new RevokeCapability.Command(node, NodeCatalogue.Uptime), CancellationToken.None);

        await ShouldRefuse(() => fixture.QueueReadingAsync(node), OperationCodes.GrantNotUsable);
    }

    [Fact]
    public async Task A_grant_for_another_reading_does_not_allow_this_one()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.Load);

        await ShouldRefuse(() => fixture.QueueReadingAsync(node, NodeCatalogue.Memory), OperationCodes.GrantNotUsable);
    }

    [Fact]
    public async Task A_configured_node_that_never_enrolled_queues_nothing_even_with_a_grant()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.RegisterAsync();
        await fixture.GrantAsync(node, NodeCatalogue.Uptime);

        await ShouldRefuse(() => fixture.QueueReadingAsync(node), OperationCodes.NodeNotEnabled);
    }

    [Fact]
    public async Task A_disabled_node_queues_nothing_even_with_a_grant()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.Uptime);
        await new DisableNode.Handler(fixture.Db).Handle(new DisableNode.Command(node), CancellationToken.None);

        await ShouldRefuse(() => fixture.QueueReadingAsync(node), OperationCodes.NodeNotEnabled);
    }

    [Fact]
    public async Task An_action_cannot_be_queued_as_a_reading()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.RestartService);

        await ShouldRefuse(() => fixture.QueueReadingAsync(node, NodeCatalogue.RestartService, new() { ["unit"] = "example.service" }), OperationCodes.NotAReading);
    }

    [Fact]
    public async Task A_capability_outside_the_catalogue_is_refused()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();

        await ShouldRefuse(() => fixture.QueueReadingAsync(node, "run-command"), OperationCodes.UnknownCapability);
    }

    [Fact]
    public async Task An_argument_the_catalogue_does_not_define_is_refused_whatever_the_text()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.ServiceState);

        await ShouldRefuse(
            () => fixture.QueueReadingAsync(node, NodeCatalogue.ServiceState, new() { ["unit"] = "example.service", ["command"] = "rm -rf /" }),
            OperationCodes.ArgumentNotAllowed);

        (await fixture.Fresh().Requests.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task A_reading_that_needs_an_argument_is_refused_without_it()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.ServiceState);

        await ShouldRefuse(() => fixture.QueueReadingAsync(node, NodeCatalogue.ServiceState), OperationCodes.ArgumentMissing);
    }
}
