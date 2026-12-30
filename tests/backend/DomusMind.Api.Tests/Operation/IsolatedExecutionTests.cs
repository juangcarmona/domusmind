using DomusMind.Agents.Contracts;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Operation;

/// <summary>Real Operation handlers/store; parent authority is a declared stand-in, not a joined Platform qualification.</summary>
public sealed partial class IsolatedExecutionTests
{
    [Fact]
    public async Task Repeated_request_returns_the_one_execution_and_claim_is_never_repeated()
    {
        await using var world = await World.CreateAsync();
        var actor = world.Actor();
        var first = await world.RequestAsync(actor);
        (await world.RequestAsync(actor)).Should().Be(first);
        (await world.Fixture.Db.Executions.CountAsync()).Should().Be(1);
        var offer = (await world.ClaimAsync()).Offer!;
        offer.ExecutionId.Should().Be(first.ExecutionId!.Value);
        offer.Instruction.Should().Be(actor.OperatorQuestion);
        offer.TargetNodeId.Should().Be(world.NodeId);
        offer.SpecificationDigest.Should().HaveLength(64);
        (await world.ClaimAsync()).Offer.Should().BeNull();
        (await world.Fixture.ClaimAsync(world.NodeId)).Should().BeEmpty("the old node transport never carries execution work");
    }

    [Fact]
    public async Task Missing_or_stale_readiness_is_a_recorded_refusal_without_erasing_permission_or_history()
    {
        await using var world = await World.CreateAsync(ready: false);
        var actor = world.Actor();
        (await world.Access.CanExecuteAsync(world.NodeId, CancellationToken.None)).Should().BeTrue();
        var refused = await world.RequestAsync(actor);
        refused.Status.Should().Be("Refused");
        var view = await world.Access.ReadAsync(actor.RootId, actor.MemberId, CancellationToken.None);
        view.Should().NotBeNull();
        view!.ProcessStopped.Should().BeTrue();
        (await world.ClaimAsync()).Offer.Should().BeNull();
        await world.AdvertiseAsync();
        world.Fixture.Time.Advance(TimeSpan.FromSeconds(16));
        (await world.RequestAsync(world.Actor())).Status.Should().Be("Refused");
    }

    [Fact]
    public async Task Another_root_is_refused_while_a_process_or_unconfirmed_execution_occupies_the_node()
    {
        await using var world = await World.CreateAsync();
        await world.RequestAsync(world.Actor());
        (await world.ClaimAsync()).Offer.Should().NotBeNull();
        var second = await world.RequestAsync(world.Actor());
        second.Status.Should().Be("Refused");
        (await world.ClaimAsync()).Offer.Should().BeNull();
    }

    [Fact]
    public async Task Evidence_is_bound_to_the_three_readers_and_success_requires_a_stored_artifact_and_observed_stop()
    {
        await using var world = await World.CreateAsync();
        var actor = world.Actor();
        var id = (await world.RequestAsync(actor)).ExecutionId!.Value;
        await world.ClaimAsync();
        await world.EventAsync(id, 1, "Starting");
        await world.EventAsync(id, 2, "Running");
        var noArtifact = () => world.EventAsync(id, 3, "Succeeded", stopped: true);
        await noArtifact.Should().ThrowAsync<OperationException>();
        var evidence = world.Evidence(id);
        var wrongSource = evidence.Select(e => e with { Source = "node:another-node/memory" }).ToArray();
        await world.Invoking(w => w.ArtifactAsync(id, wrongSource)).Should().ThrowAsync<OperationException>();
        evidence[0].Values["secret"] = "not-a-reading";
        await world.Invoking(w => w.ArtifactAsync(id, evidence)).Should().ThrowAsync<OperationException>();
        await world.ArtifactAsync(id, world.Evidence(id));
        await world.EventAsync(id, 3, "Succeeded", stopped: true);
        var result = await world.Access.ReadAsync(actor.RootId, actor.MemberId, CancellationToken.None);
        result!.State.Should().Be("Succeeded");
        result.Interpretation.Should().Be("Synthetic diagnosis.");
        result.Progress.Should().HaveCount(3);
        (await world.Access.ReadAsync(actor.RootId, Guid.NewGuid(), CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task Exact_terminal_event_replay_remains_idempotent_after_parent_authority_ends()
    {
        await using var world = await World.CreateAsync();
        var id = (await world.RequestAsync(world.Actor())).ExecutionId!.Value;
        await world.ClaimAsync();
        await world.EventAsync(id, 1, "Failed", stopped: true);
        world.Authority.Current = false;
        (await world.EventAsync(id, 1, "Failed", stopped: true)).Sequence.Should().Be(1);
        (await world.Fixture.Db.Executions.Include(e => e.Progress).SingleAsync()).Progress.Should().ContainSingle();
    }

    [Fact]
    public async Task Revocation_requests_stop_refuses_late_artifacts_and_accepts_only_the_stop_receipt()
    {
        await using var world = await World.CreateAsync();
        var id = (await world.RequestAsync(world.Actor())).ExecutionId!.Value;
        await world.ClaimAsync();
        await world.EventAsync(id, 1, "Running");
        world.Authority.Current = false;
        var continuation = await world.RenewAsync(id);
        continuation.Continue.Should().BeFalse();
        continuation.StopRequested.Should().BeTrue();
        await world.Invoking(w => w.ArtifactAsync(id, world.Evidence(id))).Should().ThrowAsync<OperationException>();
        await world.EventAsync(id, 2, "Cancelled", stopped: true);
        var execution = await world.Fixture.Db.Executions.SingleAsync();
        execution.ProcessStopped.Should().BeTrue();
        execution.Interpretation.Should().BeNull();
    }

    [Fact]
    public async Task Expiry_and_recovery_metadata_never_grant_a_second_launch()
    {
        await using var world = await World.CreateAsync();
        var actor = world.Actor();
        var id = (await world.RequestAsync(actor)).ExecutionId!.Value;
        await world.ClaimAsync();
        world.Fixture.Time.Advance(TimeSpan.FromSeconds(16));
        (await world.RenewAsync(id)).Continue.Should().BeFalse();
        (await world.RequestAsync(actor)).Status.Should().Be("Unknown");
        var recovery = await new ReadExecutionRecovery.Handler(world.Fixture.Db, world.Fixture.Time)
            .Handle(new(world.NodeId, null), CancellationToken.None);
        recovery.Should().ContainSingle().Which.State.Should().Be("Unknown");
        (await world.ClaimAsync()).Offer.Should().BeNull();
        await new ConfirmExecutionStopped.Handler(world.Fixture.Db, world.Fixture.Time)
            .Handle(new(world.NodeId, id, 1), CancellationToken.None);
        (await world.RequestAsync(actor)).Status.Should().Be("Unknown");
        await world.AdvertiseAsync();
        (await world.RequestAsync(world.Actor())).Status.Should().Be("Queued", "only a new explicit root can request another run after witnessed stop");
    }

    [Fact]
    public async Task Wrong_generation_and_unsupported_protocol_cannot_claim_or_extend_a_lease()
    {
        await using var world = await World.CreateAsync();
        var id = (await world.RequestAsync(world.Actor())).ExecutionId!.Value;
        (await world.ClaimAsync(version: 2)).Offer.Should().BeNull();
        (await world.ClaimAsync()).Offer.Should().NotBeNull();
        await world.Invoking(w => w.RenewAsync(id, generation: 2)).Should().ThrowAsync<OperationException>();
        (await world.RenewAsync(id)).Continue.Should().BeTrue();
    }

    [Fact]
    public async Task Changed_engine_advertisement_and_revoked_execution_grant_cannot_be_substituted()
    {
        await using var world = await World.CreateAsync();
        await world.AdvertiseAsync("2.1.1");
        (await world.RequestAsync(world.Actor())).Status.Should().Be("Refused");
        await world.AdvertiseAsync();
        var actor = world.Actor();
        await world.RequestAsync(actor);
        var grant = await world.Fixture.Db.Grants.SingleAsync(g => g.CapabilityId == NodeExecutionProtocol.Profile);
        grant.State = GrantState.Revoked;
        await world.Fixture.Db.SaveChangesAsync();
        (await world.ClaimAsync()).Offer.Should().BeNull();
        (await world.Fixture.Db.Executions.SingleAsync(e => e.RootWorkId == actor.RootId)).State.Should().Be(ExecutionState.Refused);
    }

    [Fact]
    public async Task Reading_only_work_cannot_create_an_execution_even_with_identical_owner_and_node()
    {
        await using var world = await World.CreateAsync();
        var reading = world.Actor() with { Kind = OperatorNodeWork.Kind };
        (await world.RequestAsync(reading)).Status.Should().Be("Refused");
        (await world.Fixture.Db.Executions.CountAsync()).Should().Be(0);
    }
}
