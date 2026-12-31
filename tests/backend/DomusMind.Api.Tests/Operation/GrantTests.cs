using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Operation;

/// <summary>Configured is not authorized (BR-CONFIGURED-IS-NOT-AUTHORIZED): grants are reviewed against the current definition.</summary>
public sealed class GrantTests
{
    [Fact]
    public void Reviewed_profiles_bind_their_own_runtime_image_and_a_changed_preparation_image_invalidates_the_hash()
    {
        var diagnosis = CapabilitySeeder.Definitions.Single(d => d.Id == NodeExecutionProtocol.Profile);
        var preparation = CapabilitySeeder.Definitions.Single(d => d.Id == RepositoryPreparationProtocol.Profile);
        diagnosis.ProfileDefinition.Should().Contain("image=" + NodeExecutionProtocol.RuntimeImage);
        preparation.ProfileDefinition.Should().Contain("image=" + RepositoryPreparationProtocol.RuntimeImage);
        var previousImage = preparation with { ProfileDefinition = preparation.ProfileDefinition!.Replace(
            RepositoryPreparationProtocol.RuntimeImage, NodeExecutionProtocol.RuntimeImage, StringComparison.Ordinal) };
        previousImage.Hash().Should().NotBe(preparation.Hash(), "reviewing the diagnosis image does not authorize the preparation image");
    }

    [Fact]
    public async Task The_seeded_catalogue_is_exactly_the_closed_list_with_definition_hashes()
    {
        await using var fixture = await OperationFixture.CreateAsync();

        var capabilities = await fixture.Fresh().Capabilities.OrderBy(c => c.Id).ToListAsync();

        capabilities.Select(c => c.Id).Should().BeEquivalentTo(NodeCatalogue.Readings.Concat(NodeCatalogue.Actions).Append(NodeExecutionProtocol.Profile)
            .Append(RepositoryPreparationProtocol.Profile).Append(RepositoryApplicationProtocol.Profile));
        capabilities.Where(c => c.Kind == CapabilityKind.Execution).Select(c => c.Id).Should()
            .BeEquivalentTo(NodeExecutionProtocol.Profile, RepositoryPreparationProtocol.Profile, RepositoryApplicationProtocol.Profile);
        capabilities.Where(c => c.Kind == CapabilityKind.Action).Select(c => c.Id).Should().BeEquivalentTo(NodeCatalogue.RestartService, NodeCatalogue.RecipeApply);
        capabilities.Should().OnlyContain(c => c.DefinitionHash.Length == 64 && c.Version == 1);
        capabilities.Select(c => c.DefinitionHash).Distinct().Should().HaveCount(capabilities.Count);
    }

    [Fact]
    public async Task Seeding_twice_changes_nothing()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var before = await fixture.Fresh().Capabilities.OrderBy(c => c.Id).Select(c => c.DefinitionHash + c.Version).ToListAsync();

        await CapabilitySeeder.SeedAsync(fixture.Db, CancellationToken.None);

        (await fixture.Fresh().Capabilities.OrderBy(c => c.Id).Select(c => c.DefinitionHash + c.Version).ToListAsync()).Should().Equal(before);
    }

    [Fact]
    public async Task A_changed_definition_is_reseeded_with_a_new_version_and_invalidates_the_review()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.Uptime);
        var before = await fixture.Fresh().Capabilities.SingleAsync(c => c.Id == NodeCatalogue.Uptime);
        var changed = CapabilitySeeder.Definitions
            .Select(d => d.Id == NodeCatalogue.Uptime ? d with { ArgumentNames = ["mount"] } : d)
            .ToArray();

        await CapabilitySeeder.SeedAsync(fixture.Db, changed, CancellationToken.None);

        var after = await fixture.Fresh().Capabilities.SingleAsync(c => c.Id == NodeCatalogue.Uptime);
        after.DefinitionHash.Should().NotBe(before.DefinitionHash);
        after.Version.Should().Be(2);
        (await fixture.Fresh().Capabilities.Where(c => c.Id != NodeCatalogue.Uptime).AllAsync(c => c.Version == 1)).Should().BeTrue();
        var grant = await fixture.Fresh().Grants.SingleAsync();
        grant.ReviewedDefinitionHash.Should().Be(before.DefinitionHash);
        var act = () => fixture.QueueReadingAsync(node, NodeCatalogue.Uptime);
        (await act.Should().ThrowAsync<OperationException>()).Which.Code.Should().Be(OperationCodes.GrantNotUsable);
    }

    [Fact]
    public async Task A_grant_records_the_reviewer_and_the_reviewed_definition()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();

        await fixture.GrantAsync(node, NodeCatalogue.Uptime, "operator");

        var grant = await fixture.Fresh().Grants.SingleAsync();
        var capability = await fixture.Fresh().Capabilities.SingleAsync(c => c.Id == NodeCatalogue.Uptime);
        grant.State.Should().Be(GrantState.Granted);
        grant.ReviewedBy.Should().Be("operator");
        grant.ReviewedAt.Should().Be(fixture.Time.GetUtcNow());
        grant.ReviewedDefinitionHash.Should().Be(capability.DefinitionHash);
    }

    [Fact]
    public async Task A_grant_with_a_review_of_another_definition_is_refused()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();

        var act = () => new GrantCapability.Handler(fixture.Db, fixture.Time).Handle(
            new GrantCapability.Command(node, NodeCatalogue.Uptime, new string('f', 64), "operator"), CancellationToken.None);

        (await act.Should().ThrowAsync<OperationException>()).Which.Code.Should().Be(OperationCodes.ReviewDoesNotMatchDefinition);
        (await fixture.Fresh().Grants.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task A_grant_for_a_capability_outside_the_catalogue_is_refused()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();

        var act = () => new GrantCapability.Handler(fixture.Db, fixture.Time).Handle(
            new GrantCapability.Command(node, "run-command", new string('a', 64), "operator"), CancellationToken.None);

        (await act.Should().ThrowAsync<OperationException>()).Which.Code.Should().Be(OperationCodes.UnknownCapability);
    }

    [Fact]
    public async Task Revoking_a_grant_marks_it_revoked_and_it_can_be_granted_again()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();
        await fixture.GrantAsync(node, NodeCatalogue.Load);

        await new RevokeCapability.Handler(fixture.Db).Handle(new RevokeCapability.Command(node, NodeCatalogue.Load), CancellationToken.None);
        (await fixture.Fresh().Grants.SingleAsync()).State.Should().Be(GrantState.Revoked);

        await fixture.GrantAsync(node, NodeCatalogue.Load);
        var grants = await fixture.Fresh().Grants.ToListAsync();
        grants.Should().ContainSingle().Which.State.Should().Be(GrantState.Granted);
    }

    [Fact]
    public async Task Revoking_a_grant_that_does_not_exist_is_refused()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var node = await fixture.EnrolledAsync();

        var act = () => new RevokeCapability.Handler(fixture.Db).Handle(new RevokeCapability.Command(node, NodeCatalogue.Load), CancellationToken.None);

        (await act.Should().ThrowAsync<OperationException>()).Which.Code.Should().Be(OperationCodes.GrantNotFound);
    }
}
