using DomusMind.Modules.Operation.Domain;

namespace DomusMind.Api.Tests.Operation;

public sealed class NodeExecutionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 7, 30, 0, TimeSpan.Zero);
    private static readonly TimeSpan Lease = TimeSpan.FromSeconds(15);
    private static NodeExecution Execution() => new()
    {
        Id = Guid.NewGuid(), RootWorkId = Guid.NewGuid(), CreatedAt = Now, NotAfter = Now.AddMinutes(2)
    };

    [Fact]
    public void One_claim_grants_a_launch_and_no_duplicate_claim_does()
    {
        var execution = Execution();
        execution.Claim(Now, Lease).Should().BeTrue();
        execution.Claim(Now, Lease).Should().BeFalse();
        execution.Generation.Should().Be(1);
        execution.State.Should().Be(ExecutionState.Claimed);
    }

    [Fact]
    public void Lease_expiry_is_unknown_and_cannot_be_renewed_or_reclaimed()
    {
        var execution = Execution();
        execution.Claim(Now, Lease).Should().BeTrue();
        execution.Record(1, 1, ExecutionState.Running, false, Now, Now).Should().BeTrue();

        execution.Renew(1, Now.Add(Lease), Lease).Should().BeFalse();
        execution.State.Should().Be(ExecutionState.Unknown);
        execution.ProcessStopped.Should().BeFalse();
        execution.Claim(Now.Add(Lease), Lease).Should().BeFalse();
        execution.Record(2, 1, ExecutionState.Succeeded, true, Now, Now.Add(Lease)).Should().BeFalse();
        execution.ReconcileStopped(2, Now.AddSeconds(16)).Should().BeFalse();
        execution.ReconcileStopped(1, Now.AddSeconds(16)).Should().BeTrue();
        execution.StopConfirmedAt.Should().Be(Now.AddSeconds(16));
        execution.State.Should().Be(ExecutionState.Unknown);
    }

    [Fact]
    public void Cancel_after_claim_is_pending_until_a_stop_is_observed_and_blocks_late_success()
    {
        var execution = Execution();
        execution.Claim(Now, Lease).Should().BeTrue();
        execution.RequestStop(Now);

        execution.State.Should().Be(ExecutionState.Claimed);
        execution.StopRequested.Should().BeTrue();
        execution.Renew(1, Now, Lease).Should().BeFalse();
        execution.Record(1, 1, ExecutionState.Succeeded, true, Now, Now).Should().BeFalse();
        execution.Record(1, 1, ExecutionState.Cancelled, false, Now, Now).Should().BeFalse();
        execution.Record(1, 1, ExecutionState.Cancelled, true, Now, Now).Should().BeTrue();
        execution.ProcessStopped.Should().BeTrue();
    }

    [Fact]
    public void Cancel_while_queued_establishes_that_no_process_was_admitted()
    {
        var execution = Execution();
        execution.RequestStop(Now);
        execution.State.Should().Be(ExecutionState.Cancelled);
        execution.ProcessStopped.Should().BeTrue();
        execution.Claim(Now, Lease).Should().BeFalse();
    }

    [Fact]
    public void Identical_event_replay_is_acknowledged_but_changed_replay_gaps_and_stale_generations_are_refused()
    {
        var execution = Execution();
        execution.Claim(Now, Lease).Should().BeTrue();
        execution.Record(1, 1, ExecutionState.Running, false, Now, Now).Should().BeTrue();
        execution.Record(1, 1, ExecutionState.Running, false, Now, Now.AddSeconds(1)).Should().BeTrue();
        execution.Record(1, 1, ExecutionState.Failed, true, Now, Now).Should().BeFalse();
        execution.Record(1, 2, ExecutionState.Running, false, Now, Now).Should().BeFalse();
        execution.Record(3, 1, ExecutionState.Succeeded, true, Now, Now).Should().BeFalse();
        execution.Progress.Should().ContainSingle();
        execution.LastSequence.Should().Be(1);
    }

    [Fact]
    public void Terminal_success_requires_observed_stop_and_preserves_exact_replay()
    {
        var execution = Execution();
        execution.Claim(Now, Lease).Should().BeTrue();
        execution.Record(1, 1, ExecutionState.Succeeded, false, Now, Now).Should().BeFalse();
        execution.Record(1, 1, ExecutionState.Succeeded, true, Now, Now).Should().BeFalse();
        execution.AttachArtifact(1, "[]", "Synthetic interpretation", Now).Should().BeTrue();
        execution.Record(1, 1, ExecutionState.Succeeded, true, Now, Now).Should().BeTrue();
        execution.Record(1, 1, ExecutionState.Succeeded, true, Now, Now.AddSeconds(1)).Should().BeTrue();
        execution.Record(2, 1, ExecutionState.Running, false, Now, Now).Should().BeFalse();
        execution.Claim(Now, Lease).Should().BeFalse();
    }

    [Fact]
    public void Renewal_is_fenced_and_never_extends_beyond_the_execution_deadline()
    {
        var execution = Execution();
        execution.Claim(Now, Lease).Should().BeTrue();
        execution.Renew(2, Now, TimeSpan.FromHours(1)).Should().BeFalse();
        execution.LeaseUntil.Should().Be(Now.Add(Lease));
        execution.Renew(1, Now, TimeSpan.FromHours(1)).Should().BeTrue();
        execution.LeaseUntil.Should().Be(execution.NotAfter);
        execution.Renew(1, execution.NotAfter, Lease).Should().BeFalse();
    }

    [Fact]
    public void Expired_queued_work_is_refused_without_admitting_a_process()
    {
        var execution = Execution();
        execution.Expire(execution.NotAfter);
        execution.State.Should().Be(ExecutionState.Refused);
        execution.ProcessStopped.Should().BeTrue();
        execution.Claim(execution.NotAfter, Lease).Should().BeFalse();
        execution.Generation.Should().Be(0);
    }

    [Fact]
    public void Artifact_is_bounded_immutable_and_never_admitted_after_cancellation()
    {
        var execution = Execution();
        execution.Claim(Now, Lease).Should().BeTrue();
        execution.AttachArtifact(2, "[]", "Wrong generation", Now).Should().BeFalse();
        execution.AttachArtifact(1, "[]", new string('x', 16385), Now).Should().BeFalse();
        execution.AttachArtifact(1, "[]", "Original", Now).Should().BeTrue();
        execution.AttachArtifact(1, "[]", "Original", Now).Should().BeTrue();
        execution.AttachArtifact(1, "[]", "Replacement", Now).Should().BeFalse();
        var cancelled = Execution();
        cancelled.Claim(Now, Lease).Should().BeTrue();
        cancelled.RequestStop(Now);
        cancelled.AttachArtifact(1, "[]", "Late answer", Now).Should().BeFalse();
        cancelled.Interpretation.Should().BeNull();
    }
}
