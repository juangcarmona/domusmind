using System.Text.Json;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Operation;

/// <summary>Results are idempotent on the request id and are stored as observations with source and time (FR-NODE-OBSERVATIONS).</summary>
public sealed class ResultTests
{
    private static async Task<(OperationFixture Fixture, Guid Node, NodeRequest Request)> ClaimedReading()
    {
        var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.Uptime);
        await fixture.QueueReadingAsync(node);
        var request = (await fixture.ClaimAsync(node)).Single();
        return (fixture, node, request);
    }

    private static async Task ShouldRefuse(Func<Task> act, string code) =>
        (await act.Should().ThrowAsync<OperationException>()).Which.Code.Should().Be(code);

    [Fact]
    public async Task A_succeeded_reading_is_stored_with_source_time_and_policy_and_completes_the_request()
    {
        var (fixture, node, request) = await ClaimedReading();
        await using var _ = fixture;
        fixture.Time.Advance(TimeSpan.FromSeconds(10));

        await fixture.ReportAsync(node, OperationFixture.ResultFor(request));

        using var db = fixture.Fresh();
        var observation = await db.Observations.SingleAsync();
        observation.NodeId.Should().Be(node);
        observation.CapabilityId.Should().Be(NodeCatalogue.Uptime);
        observation.Status.Should().Be("Succeeded");
        observation.Source.Should().Be("node:node-a/uptime");
        observation.ObservedAt.Should().Be(new DateTimeOffset(2027, 1, 15, 9, 0, 5, TimeSpan.Zero));
        observation.ReceivedAt.Should().Be(fixture.Time.GetUtcNow());
        observation.PolicyVersion.Should().Be("1");
        observation.PolicyHash.Should().Be("ab12");
        JsonSerializer.Deserialize<Dictionary<string, string>>(observation.ValueJson).Should().Equal(new Dictionary<string, string> { ["seconds"] = "86400" });
        var row = await db.Requests.SingleAsync();
        row.State.Should().Be(RequestState.Completed);
        row.Outcome.Should().Be("Succeeded");
        row.CompletedAt.Should().Be(fixture.Time.GetUtcNow());
    }

    [Fact]
    public async Task Reporting_the_same_result_twice_stores_one_observation_and_does_not_fail()
    {
        var (fixture, node, request) = await ClaimedReading();
        await using var _ = fixture;
        var result = OperationFixture.ResultFor(request);

        await fixture.ReportAsync(node, result);
        await fixture.ReportAsync(node, result);

        (await fixture.Fresh().Observations.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task A_refused_reading_is_stored_as_refused_with_the_reason_and_is_not_a_verified_observation()
    {
        var (fixture, node, request) = await ClaimedReading();
        await using var _ = fixture;

        await fixture.ReportAsync(node, OperationFixture.ResultFor(request, NodeResultStatus.Refused, values: [], reason: "not_in_policy"));

        using var db = fixture.Fresh();
        var observation = await db.Observations.SingleAsync();
        observation.Status.Should().Be("Refused");
        observation.ReasonCode.Should().Be("not_in_policy");
        (await db.Requests.SingleAsync()).Outcome.Should().Be("Refused");
    }

    [Fact]
    public async Task A_result_for_an_unknown_request_is_refused()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        var stray = new NodeRequest(Guid.NewGuid().ToString(), "key", NodeCatalogue.Uptime, []);

        await ShouldRefuse(() => fixture.ReportAsync(node, OperationFixture.ResultFor(stray)), OperationCodes.RequestNotFound);
    }

    [Fact]
    public async Task A_node_cannot_report_a_result_for_another_nodes_request()
    {
        var (fixture, _, request) = await ClaimedReading();
        await using var _ = fixture;
        var other = await fixture.EnrolledAsync("node-b", OperationFixture.FingerprintB);

        await ShouldRefuse(() => fixture.ReportAsync(other, OperationFixture.ResultFor(request)), OperationCodes.RequestNotFound);

        (await fixture.Fresh().Observations.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task A_result_with_another_idempotency_key_is_refused()
    {
        var (fixture, node, request) = await ClaimedReading();
        await using var _ = fixture;

        await ShouldRefuse(
            () => fixture.ReportAsync(node, OperationFixture.ResultFor(request with { IdempotencyKey = "different" })),
            OperationCodes.IdempotencyKeyMismatch);
    }

    [Fact]
    public async Task An_unknown_action_outcome_is_recorded_and_not_retried()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.RestartService);
        var id = await fixture.InsertActionRequestAsync(node);
        var request = (await fixture.ClaimAsync(node)).Single();

        await fixture.ReportAsync(node, OperationFixture.ResultFor(request, NodeResultStatus.Unknown, values: [], reason: "state_unconfirmed"));

        (await fixture.Fresh().Requests.SingleAsync(r => r.Id == id)).Should().Match<NodeWorkRequest>(r => r.State == RequestState.Completed && r.Outcome == "Unknown");
        fixture.Time.Advance(TimeSpan.FromHours(1));
        (await fixture.ClaimAsync(node)).Should().BeEmpty();
    }

    [Fact]
    public async Task A_late_result_for_an_action_whose_lease_expired_completes_it()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.RestartService);
        var id = await fixture.InsertActionRequestAsync(node);
        var request = (await fixture.ClaimAsync(node)).Single();
        fixture.Time.Advance(fixture.Options.Value.LeaseDuration + TimeSpan.FromMinutes(1));
        await fixture.ClaimAsync(node);

        await fixture.ReportAsync(node, OperationFixture.ResultFor(request, values: new() { ["state"] = "active" }));

        var row = await fixture.Fresh().Requests.SingleAsync(r => r.Id == id);
        row.State.Should().Be(RequestState.Completed);
        row.Outcome.Should().Be("Succeeded");
    }

    [Fact]
    public async Task A_result_updates_the_last_seen_time_of_the_node()
    {
        var (fixture, node, request) = await ClaimedReading();
        await using var _ = fixture;
        fixture.Time.Advance(TimeSpan.FromMinutes(1));

        await fixture.ReportAsync(node, OperationFixture.ResultFor(request));

        (await fixture.Fresh().Nodes.SingleAsync(n => n.Id == node)).LastSeenAt.Should().Be(fixture.Time.GetUtcNow());
    }

    [Fact]
    public async Task A_result_with_a_null_value_is_invalid_and_does_not_throw()
    {
        var result = new DomusMind.Node.Protocol.NodeResult(
            Guid.NewGuid().ToString(), "key", DomusMind.Node.Protocol.NodeResultStatus.Succeeded, null,
            new Dictionary<string, string> { ["a"] = null! }, "proc", DateTimeOffset.UtcNow, new DomusMind.Node.Protocol.PolicyInfo("1", "hash"));

        var validation = await new ReportResult.Validator().Validate(new ReportResult.Command(Guid.NewGuid(), result), CancellationToken.None);

        validation.IsValid.Should().BeFalse();
    }
}
