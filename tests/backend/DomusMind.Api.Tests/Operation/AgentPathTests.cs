using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Operation;

/// <summary>
/// BR-MACHINE-CHANGES: a change is proposed as exact text, confirmed once by the operator, and then queued once.
/// The handlers below hold those rules; the endpoints only carry them.
/// </summary>
public sealed class AgentPathTests
{
    private const string Unit = "media-sync.service";

    private static Dictionary<string, string> UnitArgs(string unit = Unit) => new() { [NodeCatalogue.UnitArgument] = unit };

    private static async Task ShouldRefuse(Func<Task> act, string code) =>
        (await act.Should().ThrowAsync<OperationException>()).Which.Code.Should().Be(code);

    private static async Task<(OperationFixture Fixture, Guid Node)> RestartGrantedAsync()
    {
        var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.RestartService);
        return (fixture, node);
    }

    private static Task<ProposeChange.Response> ProposeAsync(OperationFixture fixture, Guid node, string capability = NodeCatalogue.RestartService, Dictionary<string, string>? args = null) =>
        new ProposeChange.Handler(fixture.Db).Handle(new ProposeChange.Query(node, capability, args ?? UnitArgs()), CancellationToken.None);

    private static async Task<Guid> ConfirmAsync(OperationFixture fixture, Guid node, string? text = null, Dictionary<string, string>? args = null)
    {
        text ??= (await ProposeAsync(fixture, node, args: args)).ChangeText;
        var response = await new ConfirmChange.Handler(fixture.Db, fixture.Time).Handle(
            new ConfirmChange.Command(node, NodeCatalogue.RestartService, args ?? UnitArgs(), text, "operator"), CancellationToken.None);
        return response.ConfirmationId;
    }

    private static Task<RequestChange.Response> RequestAsync(OperationFixture fixture, Guid node, Guid confirmation, Dictionary<string, string>? args = null) =>
        new RequestChange.Handler(fixture.Db, fixture.Time, fixture.Options).Handle(
            new RequestChange.Command(node, NodeCatalogue.RestartService, args ?? UnitArgs(), confirmation, "operator-agent"), CancellationToken.None);

    [Fact]
    public async Task A_proposal_is_exact_text_naming_the_node_the_action_and_the_unit_and_changes_nothing()
    {
        var (fixture, node) = await RestartGrantedAsync();
        await using var _ = fixture;

        var proposal = await ProposeAsync(fixture, node);

        proposal.ChangeText.Should().Contain("node-a").And.Contain(Unit).And.Contain("estart");
        (await ProposeAsync(fixture, node)).ChangeText.Should().Be(proposal.ChangeText);
        (await fixture.Fresh().Confirmations.CountAsync()).Should().Be(0);
        (await fixture.Fresh().Requests.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task A_proposal_without_a_usable_grant_is_refused()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.ServiceState);

        await ShouldRefuse(() => ProposeAsync(fixture, node), OperationCodes.GrantNotUsable);
    }

    [Fact]
    public async Task A_reading_cannot_be_proposed_as_a_change()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.Uptime);

        await ShouldRefuse(() => ProposeAsync(fixture, node, NodeCatalogue.Uptime, []), OperationCodes.NotAnAction);
    }

    [Fact]
    public async Task A_proposal_with_an_argument_outside_the_catalogue_is_refused()
    {
        var (fixture, node) = await RestartGrantedAsync();
        await using var _ = fixture;

        await ShouldRefuse(() => ProposeAsync(fixture, node, args: new() { ["unit"] = Unit, ["command"] = "rm -rf /" }), OperationCodes.ArgumentNotAllowed);
        await ShouldRefuse(() => ProposeAsync(fixture, node, args: []), OperationCodes.ArgumentMissing);
    }

    [Fact]
    public async Task Confirming_records_the_operator_and_the_exact_text()
    {
        var (fixture, node) = await RestartGrantedAsync();
        await using var _ = fixture;

        var id = await ConfirmAsync(fixture, node);

        var row = await fixture.Fresh().Confirmations.SingleAsync(c => c.Id == id);
        row.NodeId.Should().Be(node);
        row.CapabilityId.Should().Be(NodeCatalogue.RestartService);
        row.ConfirmedBy.Should().Be("operator");
        row.ConfirmedAt.Should().Be(fixture.Time.GetUtcNow());
        row.UsedAt.Should().BeNull();
        row.ChangeText.Should().Contain(Unit);
    }

    [Fact]
    public async Task Confirming_text_that_is_not_the_exact_change_is_refused()
    {
        var (fixture, node) = await RestartGrantedAsync();
        await using var _ = fixture;

        await ShouldRefuse(() => ConfirmAsync(fixture, node, text: "Restart something else"), OperationCodes.ConfirmationDoesNotMatch);

        (await fixture.Fresh().Confirmations.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task A_confirmed_change_queues_one_request_that_carries_the_confirmation()
    {
        var (fixture, node) = await RestartGrantedAsync();
        await using var _ = fixture;
        var confirmation = await ConfirmAsync(fixture, node);

        var response = await RequestAsync(fixture, node, confirmation);

        var request = await fixture.Fresh().Requests.SingleAsync(r => r.Id == response.RequestId);
        request.CapabilityId.Should().Be(NodeCatalogue.RestartService);
        request.State.Should().Be(RequestState.Queued);
        request.ConfirmationId.Should().Be(confirmation);
        request.RequestedBy.Should().Be("operator-agent");
        request.ParametersJson.Should().Contain(Unit);
        (await fixture.Fresh().Confirmations.SingleAsync()).UsedAt.Should().Be(fixture.Time.GetUtcNow());
    }

    [Fact]
    public async Task A_confirmation_authorizes_one_request_only()
    {
        var (fixture, node) = await RestartGrantedAsync();
        await using var _ = fixture;
        var confirmation = await ConfirmAsync(fixture, node);
        await RequestAsync(fixture, node, confirmation);

        await ShouldRefuse(() => RequestAsync(fixture, node, confirmation), OperationCodes.ConfirmationUsed);

        (await fixture.Fresh().Requests.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Without_a_confirmation_nothing_is_queued()
    {
        var (fixture, node) = await RestartGrantedAsync();
        await using var _ = fixture;

        await ShouldRefuse(() => RequestAsync(fixture, node, Guid.NewGuid()), OperationCodes.ConfirmationNotFound);

        (await fixture.Fresh().Requests.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task A_confirmation_for_another_unit_does_not_authorize_this_one()
    {
        var (fixture, node) = await RestartGrantedAsync();
        await using var _ = fixture;
        var confirmation = await ConfirmAsync(fixture, node);

        await ShouldRefuse(() => RequestAsync(fixture, node, confirmation, UnitArgs("other.service")), OperationCodes.ConfirmationDoesNotMatch);

        (await fixture.Fresh().Requests.CountAsync()).Should().Be(0);
        (await fixture.Fresh().Confirmations.SingleAsync()).UsedAt.Should().BeNull();
    }

    [Fact]
    public async Task A_confirmation_for_another_node_does_not_authorize_this_one()
    {
        var (fixture, node) = await RestartGrantedAsync();
        await using var _ = fixture;
        var other = await fixture.EnrolledAsync("node-b", OperationFixture.FingerprintB);
        await fixture.GrantAsync(other, NodeCatalogue.RestartService);
        var confirmation = await ConfirmAsync(fixture, node);

        await ShouldRefuse(() => RequestAsync(fixture, other, confirmation), OperationCodes.ConfirmationDoesNotMatch);
    }

    [Fact]
    public async Task A_confirmation_is_live_for_a_limited_time()
    {
        var (fixture, node) = await RestartGrantedAsync();
        await using var _ = fixture;
        var confirmation = await ConfirmAsync(fixture, node);
        fixture.Time.Advance(fixture.Options.Value.ConfirmationLifetime + TimeSpan.FromSeconds(1));

        await ShouldRefuse(() => RequestAsync(fixture, node, confirmation), OperationCodes.ConfirmationNotLive);

        (await fixture.Fresh().Requests.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task A_grant_revoked_after_confirmation_stops_the_request()
    {
        var (fixture, node) = await RestartGrantedAsync();
        await using var _ = fixture;
        var confirmation = await ConfirmAsync(fixture, node);
        await new RevokeCapability.Handler(fixture.Db).Handle(new RevokeCapability.Command(node, NodeCatalogue.RestartService), CancellationToken.None);

        await ShouldRefuse(() => RequestAsync(fixture, node, confirmation), OperationCodes.GrantNotUsable);
    }

    [Fact]
    public async Task A_disabled_node_gets_no_change_request()
    {
        var (fixture, node) = await RestartGrantedAsync();
        await using var _ = fixture;
        var confirmation = await ConfirmAsync(fixture, node);
        await new DisableNode.Handler(fixture.Db).Handle(new DisableNode.Command(node), CancellationToken.None);

        await ShouldRefuse(() => RequestAsync(fixture, node, confirmation), OperationCodes.NodeNotEnabled);
    }

    [Fact]
    public async Task Observing_a_node_does_not_allow_changing_it()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.ServiceState);

        await ShouldRefuse(() => ConfirmAsync(fixture, node, text: "Restart the service"), OperationCodes.GrantNotUsable);
    }
}
