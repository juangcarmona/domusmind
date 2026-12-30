using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Tests.Execution;

public sealed class RepositoryArtifactTests
{
    private static PreparationTestObservation NotRun() => new(new string('b', 64), "not-run", null, null, null, null);

    [Fact]
    public void Actual_files_determine_additions_modifications_deletions_and_untracked_inventory()
    {
        var source = RepositorySnapshotTests.Source();
        var artifact = RepositoryArtifact.Capture(Guid.NewGuid(), source, RepositorySnapshot.Digest(source),
            [new("src/example.js", "export const value = 2;\n"), new("src/new.js", "new source\n")], NotRun(), "The engine says tests passed");
        artifact.Changes.Select(c => (c.Path, c.Kind)).Should().Equal(
            ("src/example.js", "modified"), ("src/new.js", "added"), ("test/example.test.js", "deleted"));
        artifact.Changes[0].Before.Should().Be(source.Files[0].Content);
        artifact.Changes[0].AfterSha256.Should().NotBe(artifact.Changes[0].BeforeSha256);
        artifact.UntrackedPaths.Should().Equal("src/new.js");
        artifact.Test.Outcome.Should().Be("not-run");
        artifact.Test.ExitCode.Should().BeNull();
        artifact.UnverifiedEngineClaims.Should().Contain("tests passed");
        var digest = RepositoryArtifact.Digest(artifact);
        RepositoryArtifact.Digest(artifact with { Changes = [] }).Should().NotBe(digest);
        RepositoryArtifact.Digest(artifact with { BaseRevision = new string('c', 40) }).Should().NotBe(digest);
    }

    [Fact]
    public void Changed_base_unexpected_paths_and_false_test_shapes_are_refused()
    {
        var source = RepositorySnapshotTests.Source();
        var digest = RepositorySnapshot.Digest(source);
        Action changed = () => RepositoryArtifact.Capture(Guid.NewGuid(), source with { BaseRevision = new string('d', 40) }, digest, source.Files, NotRun(), null);
        Action outside = () => RepositoryArtifact.Capture(Guid.NewGuid(), source, digest, [new(".git/config", "bad")], NotRun(), null);
        Action falsePass = () => RepositoryArtifact.Capture(Guid.NewGuid(), source, digest, source.Files, NotRun() with { ExitCode = 0 }, null);
        Action otherRecipe = () => RepositoryArtifact.Capture(Guid.NewGuid(), source, digest, source.Files,
            NotRun() with { RecipeSha256 = new string('c', 64) }, null);
        changed.Should().Throw<InvalidDataException>();
        outside.Should().Throw<InvalidDataException>();
        falsePass.Should().Throw<InvalidDataException>();
        otherRecipe.Should().Throw<InvalidDataException>();
    }

    [Fact]
    public void Witnessed_exit_requires_times_and_output_digest_without_trusting_engine_claims()
    {
        var source = RepositorySnapshotTests.Source();
        var now = DateTimeOffset.UtcNow;
        var test = new PreparationTestObservation(source.TestRecipeSha256, "exited", 1, now, now.AddSeconds(1), new string('c', 64), RepositoryPreparationProtocol.TestCommand);
        var artifact = RepositoryArtifact.Capture(Guid.NewGuid(), source, RepositorySnapshot.Digest(source), source.Files, test, "passed");
        artifact.Changes.Should().BeEmpty();
        artifact.Test.ExitCode.Should().Be(1);
        artifact.Test.Command.Should().Be(RepositoryPreparationProtocol.TestCommand);
        artifact.UnverifiedEngineClaims.Should().Be("passed");
        Action invalid = () => RepositoryArtifact.Capture(Guid.NewGuid(), source, RepositorySnapshot.Digest(source), source.Files,
            test with { FinishedAt = now.AddSeconds(-1) }, null);
        invalid.Should().Throw<InvalidDataException>();
    }
}
