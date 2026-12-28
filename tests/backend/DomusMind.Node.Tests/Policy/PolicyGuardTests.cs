using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Tests.Policy;

public sealed class PolicyGuardTests
{
    private static NodePolicy Policy() => new(
        "7",
        [
            new PolicyEntry(NodeCatalogue.ServiceState, new() { ["unit"] = "media-sync.service" }),
            new PolicyEntry(NodeCatalogue.Uptime, new()),
            new PolicyEntry(NodeCatalogue.Memory, null),
            new PolicyEntry(NodeCatalogue.Disk, new() { ["mount"] = "/srv/data" })
        ],
        [new PolicyEntry(NodeCatalogue.RestartService, new() { ["unit"] = "media-sync.service" })]);

    private static NodeRequest Request(string capability, params (string Key, string Value)[] args) =>
        new("req-1", "key-1", capability, args.ToDictionary(a => a.Key, a => a.Value));

    [Fact]
    public void A_listed_reading_with_the_listed_argument_is_allowed()
    {
        PolicyGuard.Evaluate(Request(NodeCatalogue.ServiceState, ("unit", "media-sync.service")), Policy())
            .Allowed.Should().BeTrue();
    }

    [Fact]
    public void A_listed_reading_without_arguments_is_allowed()
    {
        PolicyGuard.Evaluate(Request(NodeCatalogue.Uptime), Policy()).Allowed.Should().BeTrue();
        PolicyGuard.Evaluate(Request(NodeCatalogue.Memory), Policy()).Allowed.Should().BeTrue();
    }

    [Fact]
    public void A_listed_action_with_the_listed_unit_is_allowed()
    {
        PolicyGuard.Evaluate(Request(NodeCatalogue.RestartService, ("unit", "media-sync.service")), Policy())
            .Allowed.Should().BeTrue();
    }

    [Fact]
    public void A_reading_the_policy_does_not_list_is_refused()
    {
        var decision = PolicyGuard.Evaluate(Request(NodeCatalogue.Load), Policy());

        decision.Allowed.Should().BeFalse();
        decision.Reason.Should().Be(RefusalReason.NotListed);
    }

    [Fact]
    public void A_capability_outside_the_catalogue_is_refused()
    {
        var decision = PolicyGuard.Evaluate(Request("run-command", ("command", "id")), Policy());

        decision.Allowed.Should().BeFalse();
        decision.Reason.Should().Be(RefusalReason.UnknownCapability);
    }

    [Fact]
    public void An_unlisted_unit_is_refused_for_reading_and_for_restart()
    {
        PolicyGuard.Evaluate(Request(NodeCatalogue.ServiceState, ("unit", "other.service")), Policy())
            .Reason.Should().Be(RefusalReason.ArgumentMismatch);
        PolicyGuard.Evaluate(Request(NodeCatalogue.RestartService, ("unit", "other.service")), Policy())
            .Reason.Should().Be(RefusalReason.ArgumentMismatch);
    }

    [Fact]
    public void A_changed_argument_value_is_refused()
    {
        PolicyGuard.Evaluate(Request(NodeCatalogue.Disk, ("mount", "/srv/data/../etc")), Policy())
            .Reason.Should().Be(RefusalReason.ArgumentMismatch);
        PolicyGuard.Evaluate(Request(NodeCatalogue.ServiceState, ("unit", "MEDIA-SYNC.service")), Policy())
            .Allowed.Should().BeFalse("unit names are compared exactly");
    }

    [Fact]
    public void An_extra_argument_is_refused()
    {
        PolicyGuard.Evaluate(Request(NodeCatalogue.RestartService, ("unit", "media-sync.service"), ("force", "true")), Policy())
            .Reason.Should().Be(RefusalReason.ExtraArgument);
        PolicyGuard.Evaluate(Request(NodeCatalogue.Uptime, ("unit", "media-sync.service")), Policy())
            .Reason.Should().Be(RefusalReason.ExtraArgument);
    }

    [Fact]
    public void A_missing_argument_is_refused()
    {
        PolicyGuard.Evaluate(Request(NodeCatalogue.RestartService), Policy()).Allowed.Should().BeFalse();
    }

    [Fact]
    public void Without_a_usable_policy_every_request_is_refused()
    {
        foreach (var capability in NodeCatalogue.Readings.Concat(NodeCatalogue.Actions))
        {
            PolicyGuard.Evaluate(Request(capability), null).Reason.Should().Be(RefusalReason.PolicyUnavailable);
        }
    }

    [Fact]
    public void A_reading_listed_only_as_an_action_is_not_a_reading_grant()
    {
        var policy = new NodePolicy("1", [], [new PolicyEntry(NodeCatalogue.RestartService, new() { ["unit"] = "a.service" })]);

        PolicyGuard.Evaluate(Request(NodeCatalogue.ServiceState, ("unit", "a.service")), policy).Allowed.Should().BeFalse();
    }
}
