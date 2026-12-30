using DomusMind.Agents.Contracts;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Operation;

public sealed partial class OperationMigrationPostgreSqlTests
{
    [Fact]
    public async Task A_transient_unavailable_report_does_not_revoke_confirmed_permission_but_changed_policy_does()
    {
        await using var world = await PreparationWorld.CreateAsync(); await world.EnableApplicationAsync();
        var preview = await world.ProposeApplicationAsync(Guid.NewGuid());
        await world.ConfirmApplicationAsync(preview.Id, preview.SpecificationDigest); var p = await world.ClaimAsync();
        await world.ApplicationUnavailableAsync();
        (await world.DeriveAsync(p)).Principal.Should().NotBeNull();
        (await world.RequestApplicationAsync(p)).Status.Should().Be("Queued");
        (await world.ClaimApplicationNodeAsync()).Should().BeNull("an unavailable node cannot receive an offer");
        (await world.RequestApplicationAsync(p)).Status.Should().Be("Queued", "temporary unavailability does not consume the confirmed application");
        await world.ApplicationUnavailableAsync(new string('f', 64));
        (await world.DeriveAsync(p)).Principal.Should().BeNull();
    }

    [Fact]
    public async Task One_application_confirmation_queues_one_model_free_root_and_cannot_restart_a_completed_preparation()
    {
        await using var world = await PreparationWorld.CreateAsync(); await world.EnableApplicationAsync();
        var preview = await world.ProposeApplicationAsync(Guid.NewGuid()); preview.Confirmed.Should().BeFalse();
        preview.Scope.Operation.Should().Be(RepositoryApplicationProtocol.Operation);
        var confirmed = await Task.WhenAll(world.ConfirmApplicationAsync(preview.Id, preview.SpecificationDigest),
            world.ConfirmApplicationAsync(preview.Id, preview.SpecificationDigest));
        confirmed[0].Should().Be(confirmed[1]);
        var principal = await world.ClaimAsync(); principal.Kind.Should().Be(RepositoryApplicationWork.Kind);
        await world.AssertNoApplicationModelsAsync(principal);
        principal.RepositoryApplicationId.Should().Be(preview.Id); principal.RepositoryPreparationId.Should().BeNull();
        var requested = await world.RequestApplicationAsync(principal); requested.Status.Should().Be("Queued");
        (await world.RequestApplicationAsync(principal)).Should().Be(requested);
        var offer = (await world.ClaimApplicationNodeAsync())!;
        offer.ArtifactSha256.Should().Be(world.ApplicationArtifact); offer.BeforeSha256.Should().Be(world.ApplicationTarget.CurrentSha256);
        await using var operation = world.Operation();
        var application = await operation.Executions.SingleAsync(e => e.RootWorkId == principal.RootId);
        application.ModelName.Should().BeEmpty(); application.EngineVersion.Should().Be(RepositoryApplicationProtocol.Operation);
        (await operation.Executions.CountAsync()).Should().Be(2); (await operation.RepositoryApplications.CountAsync()).Should().Be(1);
    }

    [Theory]
    [InlineData("unknown", false)]
    [InlineData("applied", true)]
    [InlineData("applied", false)]
    public async Task Private_receipts_survive_revocation_but_only_current_observed_success_can_attach(string outcome, bool revoke)
    {
        await using var world = await PreparationWorld.CreateAsync(); await world.EnableApplicationAsync();
        var preview = await world.ProposeApplicationAsync(Guid.NewGuid());
        await world.ConfirmApplicationAsync(preview.Id, preview.SpecificationDigest); var p = await world.ClaimAsync();
        await world.RequestApplicationAsync(p); var offer = (await world.ClaimApplicationNodeAsync())!;
        if (revoke)
        {
            await using var operation = world.Operation();
            (await operation.Grants.SingleAsync(g => g.CapabilityId == RepositoryApplicationProtocol.Profile)).State = GrantState.Revoked;
            await operation.SaveChangesAsync();
        }
        (await world.ObserveApplicationAsync(offer, outcome)).Should().Be(outcome == "applied" && !revoke);
        await using var verify = world.Operation();
        (await verify.RepositoryApplications.SingleAsync()).ReceiptJson.Should().Contain(outcome);
        var execution = await verify.Executions.SingleAsync(e => e.RootWorkId == p.RootId);
        execution.EvidenceJson.Should().Match(value => outcome == "applied" && !revoke ? value != null : value == null);
    }

    [Theory]
    [InlineData("content")]
    [InlineData("base")]
    [InlineData("target")]
    [InlineData("revision")]
    [InlineData("policy")]
    [InlineData("runtime")]
    [InlineData("owner")]
    [InlineData("grant")]
    [InlineData("review-grant")]
    [InlineData("expired")]
    public async Task Changes_after_the_application_preview_refuse_confirmation_without_application_work(string change)
    {
        await using var world = await PreparationWorld.CreateAsync(); await world.EnableApplicationAsync();
        var preview = await world.ProposeApplicationAsync(Guid.NewGuid());
        switch (change)
        {
            case "content": world.ApplicationTarget = world.ApplicationTarget with { CurrentSha256 = new string('f', 64) }; break;
            case "base": world.ApplicationTarget = world.ApplicationTarget with { BaseRevision = new string('f', 40) }; break;
            case "target": world.ApplicationTarget = world.ApplicationTarget with { TargetId = Guid.NewGuid() }; break;
            case "revision": world.ApplicationTarget = world.ApplicationTarget with { Revision = Guid.NewGuid() }; break;
            case "runtime": world.ApplicationTarget = world.ApplicationTarget with { RuntimeSha256 = new string('f', 64) }; break;
            case "policy": world.ApplicationPolicy = new string('f', 64); break;
            case "owner": world.User.UserId = Guid.NewGuid(); break;
            case "expired": world.Clock.Advance(TimeSpan.FromMinutes(5)); break;
            default:
                await using (var operation = world.Operation())
                {
                    var capability = change == "grant" ? RepositoryApplicationProtocol.Profile : RepositoryPreparationProtocol.Profile;
                    (await operation.Grants.SingleAsync(g => g.CapabilityId == capability)).State = GrantState.Revoked;
                    await operation.SaveChangesAsync();
                }
                break;
        }
        await world.AdvertiseApplicationAsync();
        await world.Invoking(w => w.ConfirmApplicationAsync(preview.Id, preview.SpecificationDigest)).Should().ThrowAsync<OperationException>();
        await using var platform = world.Platform();
        (await platform.WorkItems.CountAsync(w => w.Kind == RepositoryApplicationWork.Kind)).Should().Be(0);
    }

    [Fact]
    public async Task The_expected_after_bytes_do_not_revoke_continuation_but_a_new_target_revision_does()
    {
        await using var world = await PreparationWorld.CreateAsync(); await world.EnableApplicationAsync();
        var preview = await world.ProposeApplicationAsync(Guid.NewGuid());
        await world.ConfirmApplicationAsync(preview.Id, preview.SpecificationDigest); var principal = await world.ClaimAsync();
        await world.RequestApplicationAsync(principal); await world.ClaimApplicationNodeAsync();
        world.ApplicationTarget = world.ApplicationTarget with { CurrentSha256 = preview.Scope.AfterSha256 };
        await world.AdvertiseApplicationAsync(); (await world.DeriveAsync(principal)).Principal.Should().NotBeNull();
        world.ApplicationTarget = world.ApplicationTarget with { Revision = Guid.NewGuid() };
        await world.AdvertiseApplicationAsync(); (await world.DeriveAsync(principal)).Principal.Should().BeNull();
    }
}
