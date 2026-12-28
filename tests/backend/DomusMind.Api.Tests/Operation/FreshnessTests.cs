using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Node.Protocol;

namespace DomusMind.Api.Tests.Operation;

/// <summary>Observed, last seen, unknown and configured are four different facts (FR-NODE-OBSERVATIONS).</summary>
public sealed class FreshnessTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 15, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    [Fact]
    public void A_node_never_seen_and_never_observed_is_configured()
        => Freshness.Of(null, null, Now, Window).Should().Be(FreshnessLabel.Configured);

    [Fact]
    public void A_recent_successful_observation_is_observed()
        => Freshness.Of(Now.AddMinutes(-1), Now.AddMinutes(-1), Now, Window).Should().Be(FreshnessLabel.Observed);

    [Fact]
    public void An_old_observation_from_a_node_that_is_still_calling_is_last_seen()
        => Freshness.Of(Now.AddMinutes(-2), Now.AddHours(-3), Now, Window).Should().Be(FreshnessLabel.LastSeen);

    [Fact]
    public void A_node_that_calls_but_was_never_observed_is_last_seen()
        => Freshness.Of(Now.AddMinutes(-2), null, Now, Window).Should().Be(FreshnessLabel.LastSeen);

    [Fact]
    public void A_silent_node_with_an_old_observation_is_unknown()
        => Freshness.Of(Now.AddHours(-2), Now.AddHours(-3), Now, Window).Should().Be(FreshnessLabel.Unknown);

    [Fact]
    public void A_node_seen_once_long_ago_and_never_observed_is_unknown()
        => Freshness.Of(Now.AddDays(-2), null, Now, Window).Should().Be(FreshnessLabel.Unknown);

    [Fact]
    public void The_window_boundary_counts_as_fresh()
        => Freshness.Of(Now.AddMinutes(-15), Now.AddMinutes(-15), Now, Window).Should().Be(FreshnessLabel.Observed);

    private static async Task<NodeSummary> OnlyNode(OperationFixture fixture) =>
        (await new ListNodes.Handler(fixture.Db, fixture.Time, fixture.Options).Handle(new ListNodes.Query(), CancellationToken.None)).Nodes.Single();

    [Fact]
    public async Task A_registered_node_never_observed_is_listed_as_configured_not_running()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        await fixture.RegisterAsync();

        var node = await OnlyNode(fixture);

        node.Freshness.Should().Be("Configured");
        node.State.Should().Be("Configured");
        node.LastObservedAt.Should().BeNull();
        node.Observations.Should().BeEmpty();
    }

    [Fact]
    public async Task An_observed_node_lists_the_value_source_and_age()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var id = await fixture.EnrolledAsync();
        await fixture.GrantAsync(id, NodeCatalogue.Uptime);
        await fixture.QueueReadingAsync(id);
        var request = (await fixture.ClaimAsync(id)).Single();
        await fixture.ReportAsync(id, OperationFixture.ResultFor(request, observedAt: fixture.Time.GetUtcNow()));
        fixture.Time.Advance(TimeSpan.FromMinutes(2));

        var node = await OnlyNode(fixture);

        node.Freshness.Should().Be("Observed");
        var observation = node.Observations.Should().ContainSingle().Subject;
        observation.CapabilityId.Should().Be("uptime");
        observation.Source.Should().Be("node:node-a/uptime");
        observation.AgeSeconds.Should().Be(120);
        observation.Values["seconds"].Should().Be("86400");
    }

    [Fact]
    public async Task A_node_that_stops_reporting_becomes_unknown_and_keeps_the_time_of_its_last_observation()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var id = await fixture.EnrolledAsync();
        await fixture.GrantAsync(id, NodeCatalogue.Uptime);
        await fixture.QueueReadingAsync(id);
        var request = (await fixture.ClaimAsync(id)).Single();
        var observedAt = fixture.Time.GetUtcNow();
        await fixture.ReportAsync(id, OperationFixture.ResultFor(request, observedAt: observedAt));
        fixture.Time.Advance(TimeSpan.FromHours(2));

        var node = await OnlyNode(fixture);

        node.Freshness.Should().Be("Unknown");
        node.LastObservedAt.Should().Be(observedAt);
        node.Observations.Single().AgeSeconds.Should().Be(7200);
    }

    [Fact]
    public async Task A_refused_reading_is_listed_as_refused_and_does_not_make_the_node_observed()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var id = await fixture.EnrolledAsync();
        await fixture.GrantAsync(id, NodeCatalogue.Uptime);
        await fixture.QueueReadingAsync(id);
        var request = (await fixture.ClaimAsync(id)).Single();
        await fixture.ReportAsync(id, OperationFixture.ResultFor(request, NodeResultStatus.Refused, values: [], reason: "not_in_policy"));

        var node = await OnlyNode(fixture);

        node.Freshness.Should().Be("LastSeen");
        node.Observations.Single().Status.Should().Be("Refused");
    }

    [Fact]
    public async Task Configured_enabled_and_authorized_are_separate_fields()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var id = await fixture.EnrolledAsync();
        await fixture.GrantAsync(id, NodeCatalogue.Uptime);

        var node = await OnlyNode(fixture);

        node.State.Should().Be("Enabled");
        node.Grants.Should().ContainSingle().Which.Should().Match<GrantSummary>(g => g.CapabilityId == "uptime" && g.Usable);
    }
}
