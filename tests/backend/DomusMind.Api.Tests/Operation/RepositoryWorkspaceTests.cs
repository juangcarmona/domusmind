using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DomusMind.Api.Tests.Operation;

public sealed class RepositoryWorkspaceTests
{
    private static RepositoryWorkspaceMetadata Metadata() => new(1, Guid.NewGuid(), "juangcarmona/domusmind", 1176806574,
        new string('a', 40), new string('b', 64), "node-test-v1", new string('c', 64), ["src/example.js", "src/new.js"],
        [new("src/example.js", new string('d', 64))]);
    private static RepositoryWorkspaceAvailability Availability(RepositoryWorkspaceMetadata? metadata, bool ready = true) => new(
        1, ready, RepositoryPreparationProtocol.Profile, NodeExecutionProtocol.EngineVersion, NodeExecutionProtocol.EngineSha256,
        new string('e', 64), metadata, new string('f', 64));

    [Fact]
    public async Task Available_source_does_not_grant_preparation_and_disabled_defaults_remain_closed()
    {
        await using var f = await OperationFixture.CreateAsync();
        var node = await f.EnrolledAsync();
        using var services = new ServiceCollection().AddOptions().BuildServiceProvider();
        var options = services.GetRequiredService<IOptionsMonitor<OperationOptions>>();
        var access = new OperatorRepositoryAccess(f.Db, options, f.Time);
        await new ReportRepositoryAvailability.Handler(f.Db, f.Time).Handle(new(node, Availability(Metadata())), default);
        (await access.PermittedAsync(node, default)).Should().BeFalse();
        await f.GrantAsync(node, RepositoryPreparationProtocol.Profile);
        (await access.PermittedAsync(node, default)).Should().BeFalse();
        options.CurrentValue.RepositoryPreparationEnabled = true;
        (await access.PermittedAsync(node, default)).Should().BeFalse("an explicit model is also required");
        options.CurrentValue.RepositoryPreparationModel = "local-qualification-model";
        (await access.PermittedAsync(node, default)).Should().BeTrue();
        (await access.EnrollmentAsync(node, default)).Should().NotBeNull();
        (await f.ClaimAsync(node)).Should().BeEmpty("availability never queues a legacy node operation");
        options.CurrentValue.RepositoryPreparationEnabled = false;
        (await access.EnrollmentAsync(node, default, requireFresh: false)).Should().BeNull();
    }

    [Fact]
    public async Task Expired_availability_preserves_permission_but_cannot_admit_another_preparation()
    {
        await using var f = await OperationFixture.CreateAsync();
        var node = await f.EnrolledAsync();
        await f.GrantAsync(node, RepositoryPreparationProtocol.Profile);
        using var services = new ServiceCollection().AddOptions().Configure<OperationOptions>(o =>
        { o.RepositoryPreparationEnabled = true; o.RepositoryPreparationModel = "local-test-model"; }).BuildServiceProvider();
        var access = new OperatorRepositoryAccess(f.Db, services.GetRequiredService<IOptionsMonitor<OperationOptions>>(), f.Time);
        var metadata = Metadata();
        var report = new ReportRepositoryAvailability.Handler(f.Db, f.Time);
        await report.Handle(new(node, Availability(metadata)), default);
        var enrollment = await access.EnrollmentAsync(node, default);
        enrollment!.Workspace.Should().BeEquivalentTo(metadata);
        f.Time.Advance(TimeSpan.FromSeconds(15));
        (await access.PermittedAsync(node, default)).Should().BeTrue();
        (await access.EnrollmentAsync(node, default)).Should().BeNull();
        (await access.EnrollmentAsync(node, default, requireFresh: false)).Should().NotBeNull();
        await report.Handle(new(node, Availability(null, ready: false)), default);
        (await access.EnrollmentAsync(node, default, requireFresh: false)).Should().BeNull();
        (await access.PermittedAsync(node, default)).Should().BeTrue();
    }

    [Theory]
    [InlineData("version")]
    [InlineData("path")]
    [InlineData("identity")]
    [InlineData("base")]
    [InlineData("engine")]
    [InlineData("policy")]
    public async Task Invalid_or_unqualified_metadata_cannot_establish_readiness(string change)
    {
        await using var f = await OperationFixture.CreateAsync();
        var node = await f.EnrolledAsync();
        var metadata = Metadata();
        metadata = change switch
        {
            "path" => metadata with { AllowedPaths = ["../outside"] },
            "identity" => metadata with { RepositoryId = 0 },
            "base" => metadata with { BaseRevision = "main" },
            _ => metadata
        };
        var body = Availability(metadata);
        body = change switch
        {
            "version" => body with { ProtocolVersion = 2 },
            "engine" => body with { EngineVersion = "unqualified-version" },
            "policy" => body with { PolicyHash = "" },
            _ => body
        };
        var handler = new ReportRepositoryAvailability.Handler(f.Db, f.Time);
        await handler.Invoking(h => h.Handle(new(node, body), default)).Should().ThrowAsync<OperationException>();
        (await f.Db.Nodes.SingleAsync()).RepositoryReady.Should().BeFalse();
        (await f.Db.Executions.CountAsync()).Should().Be(0);
    }
}
