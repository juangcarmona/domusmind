using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Requests;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Platform.Tests;

public sealed partial class WorkTreeTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Closing_a_root_fences_unfinished_parts_and_preserves_finished_parts(bool fail)
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true, budget: options => options.Children = 3);
        var (root, owl) = await ClaimedRootAsync(host);

        await DelegateAsync(host, owl, "finished", part: "documents");
        var finished = (await host.ClaimAsync())!;
        await host.WithQueueAsync(q => q.CompleteAsync(finished.Id, finished.Generation,
            AgentRequestPayload.Outcome(Answer, null, null), CancellationToken.None));

        await DelegateAsync(host, owl, "running", part: "renewal");
        var running = (await host.ClaimAsync())!;
        await DelegateAsync(host, owl, "queued", part: "checklist");
        var unrelatedId = await host.EnqueueAsync(deadlineIn: TimeSpan.FromHours(1), payload: Payload());

        Task<LeaseResult> CloseAsync() => host.WithQueueAsync(q => fail
            ? q.FailAsync(root.Id, root.Generation, AgentOutcomeCodes.ModelUnavailable, false, null, CancellationToken.None)
            : q.CompleteAsync(root.Id, root.Generation, AgentRequestPayload.Outcome(Answer, null, null), CancellationToken.None));

        (await CloseAsync()).Should().Be(LeaseResult.Applied);
        (await CloseAsync()).Should().Be(LeaseResult.AlreadyApplied);
        (await host.GetAsync(root.Id))!.Status.Should().Be(fail ? WorkStatus.Failed : WorkStatus.Completed);
        (await RefusalAsync(host, running)).Should().Be(AgentRefusal.Conflict);
        (await host.WithQueueAsync(q => q.HeartbeatAsync(running.Id, running.Generation, CancellationToken.None))).Should().Be(LeaseResult.Stale);
        (await host.WithQueueAsync(q => q.CompleteAsync(running.Id, running.Generation, "{}", CancellationToken.None))).Should().Be(LeaseResult.Stale);
        (await host.WithQueueAsync(q => q.TryChargeCallAsync(running.Id.Value, running.Generation, CancellationToken.None))).Should().BeFalse();
        (await host.WithQueueAsync(q => q.GetBudgetAsync(root.Id.Value, CancellationToken.None)))!.ModelCallsUsed.Should().Be(0);
        (await host.ClaimAsync())!.Id.Should().Be(unrelatedId);
        (await host.ClaimAsync()).Should().BeNull();

        using var scope = host.Scope();
        var handler = ActivatorUtilities.CreateInstance<GetAgentRequest.Handler>(scope.ServiceProvider, (ICurrentUser)new FakeUser(Alice), new HouseholdAccess());
        var result = (await handler.Handle(new GetAgentRequest.Query(root.Id.Value), CancellationToken.None)).Value!;
        result.Contributions.Should().BeEquivalentTo(
            [new AgentContribution("beaver", "documents", ContributionStatuses.Completed),
             new AgentContribution("beaver", "renewal", ContributionStatuses.Cancelled),
             new AgentContribution("beaver", "checklist", ContributionStatuses.Cancelled)]);
        AgentRequestPayload.AnswerOf((await host.GetAsync(finished.Id))!.Outcome).Should().Be(Answer);
    }

    [Fact]
    public async Task A_root_queued_for_retry_preserves_its_current_parts()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var (root, owl) = await ClaimedRootAsync(host);
        await DelegateAsync(host, owl, "running");
        var running = (await host.ClaimAsync())!;

        (await host.WithQueueAsync(q => q.FailAsync(root.Id, root.Generation, AgentOutcomeCodes.ModelUnavailable, true, null, CancellationToken.None)))
            .Should().Be(LeaseResult.Applied);
        (await host.GetAsync(root.Id))!.Status.Should().Be(WorkStatus.Queued);
        (await RefusalAsync(host, running)).Should().BeNull();
        (await host.WithQueueAsync(q => q.TryChargeCallAsync(running.Id.Value, running.Generation, CancellationToken.None))).Should().BeTrue();
        (await host.WithQueueAsync(q => q.CompleteAsync(running.Id, running.Generation, "{}", CancellationToken.None))).Should().Be(LeaseResult.Applied);
    }

    [Fact]
    public async Task A_root_that_loses_its_last_lease_cancels_its_unfinished_parts()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        await host.EnqueueAsync(deadlineIn: TimeSpan.FromHours(1), maxAttempts: 1, payload: Payload());
        var root = (await host.ClaimAsync())!;
        var owl = await PrincipalAsync(host, root);
        await DelegateAsync(host, owl, "running");
        host.Fake!.Advance(TimeSpan.FromSeconds(1));
        var running = (await host.ClaimAsync())!;
        await DelegateAsync(host, owl, "queued");

        // The root's lease expires first. Its part still has a current lease.
        host.Fake.Advance(host.Options.LeaseDuration - TimeSpan.FromSeconds(1));
        (await host.ReapAsync()).Should().Be(new ReapResult(0, 0, 1));
        (await host.GetAsync(root.Id))!.OutcomeCode.Should().Be(AgentOutcomeCodes.LeaseLost);
        (await host.GetAsync(running.Id))!.Status.Should().Be(WorkStatus.Cancelled);
        (await host.ClaimAsync()).Should().BeNull();
    }

    [Fact]
    public async Task Parts_left_unfinished_by_an_older_core_are_fenced_before_the_reaper_cleans_them_up()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var (root, owl) = await ClaimedRootAsync(host);
        await DelegateAsync(host, owl, "running");
        var running = (await host.ClaimAsync())!;
        await DelegateAsync(host, owl, "queued");
        await ScalarAsync<Guid>(host, "UPDATE platform.work_items SET status='failed' WHERE id=@id RETURNING id", ("id", root.Id.Value));

        (await RefusalAsync(host, running)).Should().Be(AgentRefusal.Conflict);
        using var scope = host.Scope();
        var requesters = scope.ServiceProvider.GetRequiredService<IWorkRequesters>();
        (await requesters.RequesterOfAsync(running.Id.Value, running.Generation, CancellationToken.None)).Should().BeNull();
        (await host.ClaimAsync()).Should().BeNull();
        (await host.WithQueueAsync(q => q.TryChargeCallAsync(running.Id.Value, running.Generation, CancellationToken.None))).Should().BeFalse();
        (await host.WithQueueAsync(q => q.MarkDocumentDerivedAsync(running.Id.Value, running.Generation, CancellationToken.None))).Should().BeFalse();
        (await host.WithQueueAsync(q => q.CompleteAsync(running.Id, running.Generation, "{}", CancellationToken.None))).Should().Be(LeaseResult.Stale);

        await host.WithQueueAsync(q => q.ReapAsync(CancellationToken.None));
        var stopped = await RowsAsync(host, "SELECT status FROM platform.work_items WHERE parent_id=@id", ("id", root.Id.Value));
        stopped.Select(r => r[0]).Should().Equal(WorkStatus.Cancelled, WorkStatus.Cancelled);
    }
}
