using DomusMind.Agents.Contracts;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Operation;

public sealed partial class OperationMigrationPostgreSqlTests
{
    [Fact]
    public async Task Confirmed_root_derives_one_preparation_tool_and_duplicate_delivery_has_one_execution()
    {
        await using var world = await PreparationWorld.CreateAsync();
        var preview = await world.ProposeAsync(Guid.NewGuid());
        var accepted = await world.ConfirmAsync(preview.Id, preview.SpecificationDigest);
        var principal = await world.ClaimAsync();
        principal.Kind.Should().Be(RepositoryPreparationWork.Kind);
        principal.RootId.Should().Be(accepted.RootWorkId);
        principal.RepositoryPreparationId.Should().Be(preview.Id);
        principal.Tools.Should().Equal(RepositoryPreparationWork.Tool);
        principal.OperatorQuestion.Should().Be(preview.Scope.Question);
        principal.MayUse(OperatorNodeWork.ReadTool).Should().BeFalse();
        principal.MayUse(ToolNames.ReadHome).Should().BeFalse();
        var requested = await world.RequestAsync(principal);
        requested.Status.Should().Be("Queued");
        (await world.RequestAsync(principal)).Should().Be(requested);
        await using var operation = world.Operation();
        var execution = await operation.Executions.SingleAsync();
        execution.ProfileId.Should().Be(RepositoryPreparationProtocol.Profile);
        execution.SpecificationDigest.Should().Be(preview.SpecificationDigest);
        execution.Instruction.Should().Be(preview.Scope.Question);
        (await operation.Requests.CountAsync()).Should().Be(0, "preparation never becomes a legacy reading/action");
        (await new ReadExecutionRecovery.Handler(operation, world.Clock).Handle(new(principal.OperatorNodeId!.Value, execution.Id), default))
            .Should().BeEmpty("diagnosis recovery cannot select a repository execution");
    }

    [Theory]
    [InlineData("source")]
    [InlineData("policy")]
    [InlineData("runtime")]
    [InlineData("model")]
    [InlineData("profile")]
    [InlineData("grant")]
    public async Task A_claim_loses_preparation_authority_when_its_confirmed_inputs_or_permission_change(string change)
    {
        await using var world = await PreparationWorld.CreateAsync();
        var preview = await world.ProposeAsync(Guid.NewGuid());
        await world.ConfirmAsync(preview.Id, preview.SpecificationDigest);
        var principal = await world.ClaimAsync();
        switch (change)
        {
            case "source": world.Metadata = world.Metadata with { SourceSha256 = new string('f', 64) }; break;
            case "policy": world.Policy = new string('f', 64); break;
            case "runtime": world.RuntimeHash = new string('a', 64); break;
            case "model": world.Options.CurrentValue.RepositoryPreparationModel = "new-local-model"; break;
            case "profile": world.Profiles.Value = world.Profiles.Value! with { Revision = Guid.NewGuid() }; break;
            case "grant":
                await using (var operation = world.Operation())
                {
                    (await operation.Grants.SingleAsync()).State = GrantState.Revoked;
                    await operation.SaveChangesAsync();
                }
                break;
        }
        await world.AdvertiseAsync();
        (await world.DeriveAsync(principal)).Principal.Should().BeNull();
        (await world.RequestAsync(principal)).Status.Should().Be("Refused");
        await using var verify = world.Operation();
        (await verify.Executions.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task A_diagnosis_or_family_kind_cannot_use_preparation_even_with_a_copied_tool_name()
    {
        await using var world = await PreparationWorld.CreateAsync();
        var preview = await world.ProposeAsync(Guid.NewGuid());
        await world.ConfirmAsync(preview.Id, preview.SpecificationDigest);
        var principal = await world.ClaimAsync();
        foreach (var kind in new[] { IsolatedNodeWork.Kind, OperatorNodeWork.Kind, "agent-request" })
            (await world.RequestAsync(principal with { Kind = kind })).Status.Should().Be("Refused");
        await using var operation = world.Operation();
        (await operation.Executions.CountAsync()).Should().Be(0);
    }
}
