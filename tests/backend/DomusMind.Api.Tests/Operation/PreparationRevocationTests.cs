using System.Text.Json.Nodes;
using DomusMind.Modules.ModelGateway.Contracts;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Operation;

public sealed partial class OperationMigrationPostgreSqlTests
{
    [Theory]
    [InlineData("profile")]
    [InlineData("node-grant")]
    public async Task Running_preparation_revocation_refuses_models_and_success_but_accepts_attributable_stopped_cancellation(string revoked)
    {
        await using var world = await PreparationWorld.CreateAsync();
        var source = new RepositorySourceSnapshot(1, world.Metadata.WorkspaceId, world.Metadata.RepositoryFullName, world.Metadata.RepositoryId,
            world.Metadata.BaseRevision, "node-test-v1", world.Metadata.TestRecipeSha256, ["src/example.js"], [new("src/example.js", "before\n")]);
        world.Metadata = RepositorySnapshot.Metadata(source); await world.AdvertiseAsync();
        var preview = await world.ProposeAsync(Guid.NewGuid());
        await world.ConfirmAsync(preview.Id, preview.SpecificationDigest); var root = await world.ClaimAsync();
        await world.RequestAsync(root); var offer = (await world.ClaimNodeAsync())!;
        await world.PreparationEventAsync(offer, 1, "Running");
        var models = new PreparationModelProbe();
        (await world.PreparationModelAsync(offer, models)).StatusCode.Should().Be(200);
        models.Calls.Should().Be(1);
        var now = world.Clock.GetUtcNow();
        var artifact = RepositoryArtifact.Capture(offer.Execution.ExecutionId, source, world.Metadata.SourceSha256,
            [new("src/example.js", "private captured change\n")],
            new(source.TestRecipeSha256, "exited", 0, now, now, new string('b', 64), RepositoryPreparationProtocol.TestCommand), null);
        var digest = RepositoryArtifact.Digest(artifact);
        await world.CaptureAsync(offer.Execution.ExecutionId, new(offer.Execution.Generation, digest, artifact));
        (await world.AttachAsync(offer.Execution.ExecutionId, offer.Execution.Generation, digest)).Should().BeTrue("the candidate is publishable before revocation");
        if (revoked == "profile") world.Profiles.Value = world.Profiles.Value! with { Revision = Guid.NewGuid() };
        else
        {
            await using var operation = world.Operation();
            (await operation.Grants.SingleAsync(g => g.CapabilityId == RepositoryPreparationProtocol.Profile)).State = GrantState.Revoked;
            await operation.SaveChangesAsync();
        }
        (await world.PreparationModelAsync(offer, models)).StatusCode.Should().Be(409);
        models.Calls.Should().Be(1, "revoked preparation work must never reach the provider again");
        (await world.AttachAsync(offer.Execution.ExecutionId, offer.Execution.Generation, digest)).Should().BeFalse();
        (await world.RenewPreparationAsync(offer)).Should().Match<NodeExecutionContinuation>(r => !r.Continue && r.StopRequested);
        await using (var operation = world.Operation())
        {
            var recovery = (await new ReadExecutionRecovery.Handler(operation, world.Clock).Handle(new(world.Profiles.Value!.NodeId,
                offer.Execution.ExecutionId, RepositoryPreparationProtocol.Profile), default)).Should().ContainSingle().Which;
            recovery.ExecutionId.Should().Be(offer.Execution.ExecutionId); recovery.Generation.Should().Be(offer.Execution.Generation);
            recovery.StopRequested.Should().BeTrue(); recovery.ProcessStopped.Should().BeFalse();
        }
        await world.Invoking(w => w.PreparationEventAsync(offer, 2, "Succeeded", true)).Should().ThrowAsync<OperationException>();
        await world.PreparationEventAsync(offer, 2, "Cancelled", true);
        await using var verify = world.Operation();
        var stopped = await verify.Executions.Include(e => e.Progress).SingleAsync();
        stopped.State.Should().Be(ExecutionState.Cancelled); stopped.ProcessStopped.Should().BeTrue();
        stopped.Progress.Select(p => p.State).Should().Equal(ExecutionState.Running, ExecutionState.Cancelled);
        (await verify.RepositoryPreparations.SingleAsync()).ArtifactSha256.Should().Be(digest);
        var visible = await new OperatorNodeExecutionAccess(verify, new OperatorNodeReadAccess(verify), world.Options, world.Clock)
            .ReadAsync(root.RootId, root.MemberId, default);
        visible!.Interpretation.Should().BeNull();
        (await world.ClaimNodeAsync()).Should().BeNull();
    }

    private sealed class PreparationModelProbe : IWorkChatCompletion
    {
        internal int Calls;
        public Task<WorkChatCompletionResponse> CompleteAsync(Guid id, int generation, JsonObject body, CancellationToken ct)
        {
            Calls++;
            return Task.FromResult(new WorkChatCompletionResponse(200, "{\"content\":\"private synthetic model response\"}", "local-fixture", "real"));
        }
    }

    private sealed partial class PreparationWorld
    {
        internal async Task<WorkChatCompletionResponse> PreparationModelAsync(RepositoryPreparationOffer offer, PreparationModelProbe models)
        {
            await using var scope = new PreparationScope(this);
            return await new CompleteExecutionModel.Handler(scope.Operation,
                new(scope.Operation, new OperatorNodeReadAccess(scope.Operation), Options, Clock), scope.Authority, scope.Leases, Clock, models)
                .Handle(new(Profiles.Value!.NodeId, offer.Execution.ExecutionId, new(offer.Execution.Generation,
                    new JsonObject { ["model"] = NodeExecutionProtocol.ModelAlias, ["stream"] = false,
                        ["messages"] = new JsonArray(new JsonObject { ["role"] = "user", ["content"] = "Synthetic bounded preparation." }) })), default);
        }
        internal async Task<NodeExecutionContinuation> RenewPreparationAsync(RepositoryPreparationOffer offer)
        {
            await using var scope = new PreparationScope(this);
            return await new RenewNodeExecution.Handler(scope.Operation,
                new(scope.Operation, new OperatorNodeReadAccess(scope.Operation), Options, Clock), scope.Authority, scope.Leases, Clock)
                .Handle(new(Profiles.Value!.NodeId, offer.Execution.ExecutionId, new(offer.Execution.Generation, 1)), default);
        }
        internal async Task PreparationEventAsync(RepositoryPreparationOffer offer, long sequence, string state, bool stopped = false)
        {
            await using var scope = new PreparationScope(this);
            await new ReportExecutionEvent.Handler(scope.Operation,
                new(scope.Operation, new OperatorNodeReadAccess(scope.Operation), Options, Clock), scope.Authority, scope.Leases, Clock)
                .Handle(new(Profiles.Value!.NodeId, offer.Execution.ExecutionId,
                    new(sequence, offer.Execution.Generation, state, stopped, Clock.GetUtcNow())), default);
        }
    }
}
