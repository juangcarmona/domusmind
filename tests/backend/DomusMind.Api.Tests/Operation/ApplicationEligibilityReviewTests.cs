using System.Security.Cryptography;
using System.Text;
using DomusMind.Modules.Operation;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Operation;

public sealed partial class OperationMigrationPostgreSqlTests
{
    [Theory]
    [InlineData("multiple")]
    [InlineData("addition")]
    [InlineData("deletion")]
    [InlineData("untracked")]
    [InlineData("failed-tests")]
    [InlineData("unproven-completion")]
    public async Task Ineligible_application_preserves_the_exact_private_artifact_for_review(string variant)
    {
        await using var world = await PreparationWorld.CreateAsync();
        await world.EnableApplicationAsync(source => source with
        {
            AllowedPaths = ["src/example.js", "src/extra.js"],
            Files = variant == "multiple" ? [.. source.Files, new("src/extra.js", "before-extra\n")] : source.Files
        }, artifact => variant switch
        {
            "multiple" => artifact with { Changes = [artifact.Changes.Single(c => c.Path == "src/example.js"),
                new("src/extra.js", "modified", Hash("before-extra\n"), Hash("after-extra\n"), "before-extra\n", "after-extra\n")] },
            "addition" => artifact with { Changes = [new("src/extra.js", "added", null, Hash("after-extra\n"), null, "after-extra\n")], UntrackedPaths = ["src/extra.js"] },
            "deletion" => artifact with { Changes = [artifact.Changes[0] with { Kind = "deleted", After = null, AfterSha256 = null }] },
            "untracked" => artifact with { Changes = [.. artifact.Changes, new("src/extra.js", "added", null, Hash("after-extra\n"), null, "after-extra\n")], UntrackedPaths = ["src/extra.js"] },
            "failed-tests" => artifact with { Test = artifact.Test with { ExitCode = 1 } },
            _ => artifact
        }, complete: variant != "unproven-completion");
        var before = (await world.ReadAsync(world.ApplicationPreparationId)).Review!;
        before.ArtifactSha256.Should().Be(world.ApplicationArtifact);
        await using var snapshot = world.Operation();
        var original = (await snapshot.RepositoryPreparations.AsNoTracking().SingleAsync()).ArtifactJson;
        await world.Invoking(w => w.ProposeApplicationAsync(Guid.NewGuid())).Should().ThrowAsync<OperationException>()
            .Where(e => e.Code == OperationCodes.ApplicationChanged);
        var after = (await world.ReadAsync(world.ApplicationPreparationId)).Review!;
        after.Should().BeEquivalentTo(before);
        await using var verify = world.Operation();
        (await verify.RepositoryPreparations.AsNoTracking().SingleAsync()).ArtifactJson.Should().Be(original);
        (await verify.RepositoryApplications.CountAsync()).Should().Be(0);
        (await verify.Executions.CountAsync()).Should().Be(1);
        var owner = world.User.UserId; world.User.UserId = Guid.NewGuid();
        await world.Invoking(w => w.ReadAsync(world.ApplicationPreparationId)).Should().ThrowAsync<OperationException>();
        world.User.UserId = owner;
        (await world.ReadAsync(world.ApplicationPreparationId)).Review!.Should().BeEquivalentTo(before);
    }

    private static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
