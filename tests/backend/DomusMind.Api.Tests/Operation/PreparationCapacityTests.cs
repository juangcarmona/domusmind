using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Modules.Operation;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Operation;

public sealed partial class OperationMigrationPostgreSqlTests
{
    [Fact]
    [SupportedOSPlatform("linux")]
    public async Task Thirty_two_retained_preparations_close_node_admission_and_Core_refuses_without_discarding_evidence()
    {
        if (!OperatingSystem.IsLinux()) return;
        await using var world = await PreparationWorld.CreateAsync();
        await using var node = new NodeRetentionFixture(RepositoryPreparationProtocol.Profile, world.Metadata.WorkspaceId, async body =>
        {
            await using var operation = world.Operation();
            await new ReportRepositoryAvailability.Handler(operation, world.Clock).Handle(new(world.Profiles.Value!.NodeId,
                JsonSerializer.Deserialize(body, RepositoryPreparationJson.Default.RepositoryWorkspaceAvailability)!), default);
        });
        await node.ReportClosedCapacityAsync();
        await world.Invoking(w => w.ProposeAsync(Guid.NewGuid())).Should().ThrowAsync<OperationException>()
            .Where(e => e.Code == OperationCodes.PreparationChanged);
        await using var verify = world.Operation();
        (await verify.RepositoryPreparations.CountAsync()).Should().Be(0);
        (await verify.Executions.CountAsync()).Should().Be(0);
    }
}
