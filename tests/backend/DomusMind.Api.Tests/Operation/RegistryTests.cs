using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Operation;

/// <summary>Node registry: a machine is known by its node name only (ADR-0019, FR-NODE-OBSERVATIONS).</summary>
public sealed class RegistryTests
{
    [Fact]
    public async Task A_registered_node_is_configured_and_has_no_certificate()
    {
        await using var fixture = await OperationFixture.CreateAsync();

        var id = await fixture.RegisterAsync("node-a");

        var node = await fixture.Fresh().Nodes.SingleAsync(n => n.Id == id);
        node.Name.Should().Be("node-a");
        node.State.Should().Be(NodeState.Configured);
        node.CertificateFingerprint.Should().BeNull();
        node.EnrolledAt.Should().BeNull();
        node.LastSeenAt.Should().BeNull();
    }

    [Fact]
    public async Task A_second_node_with_the_same_name_is_refused()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        await fixture.RegisterAsync("node-a");

        var act = () => fixture.RegisterAsync("node-a");

        (await act.Should().ThrowAsync<OperationException>()).Which.Code.Should().Be(OperationCodes.NodeNameTaken);
    }

    [Theory]
    [InlineData("node-a", true)]
    [InlineData("edge-2.example", true)]
    [InlineData("", false)]
    [InlineData("Node A", false)]
    [InlineData("../etc", false)]
    [InlineData("node_a", false)]
    [InlineData("-leading", false)]
    public async Task The_node_name_validator_accepts_only_plain_lowercase_names(string name, bool valid)
    {
        var result = await new RegisterNode.Validator().Validate(new RegisterNode.Command(name), CancellationToken.None);

        result.IsValid.Should().Be(valid);
    }

    [Fact]
    public async Task A_name_longer_than_sixty_three_characters_is_invalid()
    {
        var result = await new RegisterNode.Validator().Validate(new RegisterNode.Command(new string('a', 64)), CancellationToken.None);

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Disabling_a_node_sets_its_state_and_an_unknown_node_is_refused()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var id = await fixture.EnrolledAsync();
        var handler = new DisableNode.Handler(fixture.Db);

        await handler.Handle(new DisableNode.Command(id), CancellationToken.None);

        (await fixture.Fresh().Nodes.SingleAsync()).State.Should().Be(NodeState.Disabled);
        var act = () => handler.Handle(new DisableNode.Command(Guid.NewGuid()), CancellationToken.None);
        (await act.Should().ThrowAsync<OperationException>()).Which.Code.Should().Be(OperationCodes.NodeNotFound);
    }
}
