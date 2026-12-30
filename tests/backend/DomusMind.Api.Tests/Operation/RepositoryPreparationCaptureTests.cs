using System.Security.Cryptography;
using System.Text.Json;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Operation;

public sealed partial class OperationMigrationPostgreSqlTests
{
    [Theory]
    [InlineData(false, 0, true)]
    [InlineData(false, 1, false)]
    [InlineData(true, 0, false)]
    public async Task Actual_capture_is_immutable_and_late_or_failed_test_evidence_cannot_become_success(bool loseAuthority, int exitCode, bool mayAttach)
    {
        await using var world = await PreparationWorld.CreateAsync();
        var preview = await world.ProposeAsync(Guid.NewGuid());
        await world.ConfirmAsync(preview.Id, preview.SpecificationDigest);
        await world.RequestAsync(await world.ClaimAsync());
        var offered = await world.ClaimNodeAsync();
        offered.Should().NotBeNull();
        var id = offered!.Execution.ExecutionId;
        var generation = offered.Execution.Generation;
        var now = world.Clock.GetUtcNow();
        var artifact = new RepositoryPreparationArtifact(1, id, preview.Scope.WorkspaceId,
            preview.Scope.RepositoryFullName, preview.Scope.RepositoryId, preview.Scope.BaseRevision, preview.Scope.SourceSha256,
            RepositoryPreparationProtocol.Profile, preview.Scope.AllowedPaths, [], [],
            new(preview.Scope.TestRecipeSha256, "exited", exitCode, now, now.AddMilliseconds(10), new string('a', 64), RepositoryPreparationProtocol.TestCommand),
            "The CLI claims everything passed; only the separate test receipt is evidence.");
        string Digest(RepositoryPreparationArtifact value) => Convert.ToHexStringLower(SHA256.HashData(
            JsonSerializer.SerializeToUtf8Bytes(value, RepositoryPreparationJson.Default.RepositoryPreparationArtifact)));
        var hash = Digest(artifact);
        if (loseAuthority)
        {
            await using var operation = world.Operation();
            (await operation.Grants.SingleAsync()).State = GrantState.Revoked;
            (await operation.Executions.SingleAsync()).MarkUnknown(now);
            await operation.SaveChangesAsync();
        }
        await world.CaptureAsync(id, new(generation, hash, artifact));
        await world.CaptureAsync(id, new(generation, hash, artifact));
        (await world.AttachAsync(id, generation, hash)).Should().Be(mayAttach);
        var changed = artifact with { UnverifiedEngineClaims = "Changed after capture" };
        await FluentActions.Awaiting(() => world.CaptureAsync(id, new(generation, Digest(changed), changed))).Should().ThrowAsync<OperationException>();
        await using var stored = world.Operation();
        var preparation = await stored.RepositoryPreparations.SingleAsync();
        preparation.ArtifactSha256.Should().Be(hash);
        var execution = await stored.Executions.SingleAsync();
        execution.Interpretation.Should().Be(mayAttach ? "Repository preparation captured: 0 changed files; node --test /recipe/tests.mjs exited 0." : null);
        execution.State.Should().NotBe(ExecutionState.Succeeded, "capture alone cannot establish completed work or a stopped process");
    }
}
