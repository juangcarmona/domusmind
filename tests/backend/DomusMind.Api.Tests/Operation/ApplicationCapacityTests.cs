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
    public async Task Thirty_two_retained_applications_close_admission_preserving_pending_receipts_and_private_review()
    {
        if (!OperatingSystem.IsLinux()) return;
        await using var world = await PreparationWorld.CreateAsync();
        await world.EnableApplicationAsync();
        var review = (await world.ReadAsync(world.ApplicationPreparationId)).Review!;
        await using var node = new NodeRetentionFixture(RepositoryApplicationProtocol.Profile, world.ApplicationTarget.TargetId, async body =>
        {
            await using var operation = world.Operation();
            await new ReportApplicationAvailability.Handler(operation, world.Clock).Handle(new(world.Profiles.Value!.NodeId,
                JsonSerializer.Deserialize(body, RepositoryApplicationJson.Default.RepositoryApplicationAvailability)!), default);
        });
        await node.ReportClosedCapacityAsync();
        await world.Invoking(w => w.ProposeApplicationAsync(Guid.NewGuid())).Should().ThrowAsync<OperationException>()
            .Where(e => e.Code == OperationCodes.ApplicationChanged);
        (await world.ReadAsync(world.ApplicationPreparationId)).Review.Should().BeEquivalentTo(review);
        await using var verify = world.Operation();
        (await verify.RepositoryApplications.CountAsync()).Should().Be(0);
        (await verify.Executions.CountAsync()).Should().Be(1);
    }
}
