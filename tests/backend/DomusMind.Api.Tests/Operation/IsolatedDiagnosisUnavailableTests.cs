using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Operation;

public sealed partial class IsolatedExecutionTests
{
    [Theory]
    [InlineData("missing")]
    [InlineData("engine-version")]
    [InlineData("isolation")]
    public async Task Unavailable_diagnosis_identifies_the_requested_profile_without_substituting_identity_or_engine(string unavailable)
    {
        await using var world = await World.CreateAsync(ready: false);
        if (unavailable == "engine-version") await world.AdvertiseAsync("unqualified-engine-version");
        if (unavailable == "isolation")
            await new ReportExecutionAvailability.Handler(world.Fixture.Db, world.Fixture.Time).Handle(new(world.NodeId,
                new(1, NodeExecutionProtocol.Profile, NodeExecutionProtocol.EngineVersion, NodeExecutionProtocol.EngineSha256,
                    new string('a', 64), false)), default);
        var actor = world.Actor();
        var refusal = await world.RequestAsync(actor);
        refusal.Status.Should().Be("Refused");
        var retained = await world.Fixture.Db.Executions.SingleAsync();
        retained.Id.Should().Be(refusal.ExecutionId!.Value);
        retained.ProfileId.Should().Be(NodeExecutionProtocol.Profile);
        retained.EngineVersion.Should().Be(NodeExecutionProtocol.EngineVersion);
        retained.ModelName.Should().Be("model-a");
        retained.OwnerId.Should().Be(actor.MemberId);
        retained.TargetNodeId.Should().Be(world.NodeId);
        retained.ExecutorNodeId.Should().Be(world.NodeId);
        var visible = (await world.Access.ReadAsync(actor.RootId, actor.MemberId, default))!;
        visible.State.Should().Be("Refused"); visible.ProcessStopped.Should().BeTrue();
        visible.EngineVersion.Should().Be(retained.EngineVersion);
        visible.TargetNodeId.Should().Be(world.NodeId); visible.ExecutorNodeId.Should().Be(world.NodeId);
        visible.Interpretation.Should().BeNull(); visible.EvidenceJson.Should().BeNull(); visible.Progress.Should().BeEmpty();
        (await world.ClaimAsync()).Offer.Should().BeNull();
        (await world.Fixture.ClaimAsync(world.NodeId)).Should().BeEmpty();
        (await world.Access.ReadAsync(actor.RootId, Guid.NewGuid(), default)).Should().BeNull();
        (await world.Fixture.Db.Executions.CountAsync()).Should().Be(1, "refusal cannot create a fallback execution");
    }
}
