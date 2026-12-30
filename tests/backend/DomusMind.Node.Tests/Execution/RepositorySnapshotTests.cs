using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Tests.Execution;

public sealed class RepositorySnapshotTests
{
    internal static RepositorySourceSnapshot Source() => new(1, Guid.Parse("2d4d7b48-6726-434a-824f-661000000001"),
        "juangcarmona/domusmind", 1176806574, new string('a', 40), "node-test-v1", new string('b', 64),
        ["src/example.js", "test/example.test.js", "src/new.js"],
        [new("src/example.js", "export const value = 1;\n"), new("test/example.test.js", "// existing test\n")]);

    [Fact]
    public void Enrollment_metadata_contains_source_identity_and_hashes_without_private_source_bodies()
    {
        var source = Source();
        var metadata = RepositorySnapshot.Metadata(source);
        RepositoryWorkspaceRules.Valid(metadata).Should().BeTrue();
        metadata.SourceSha256.Should().Be(RepositorySnapshot.Digest(source));
        metadata.Files.Should().HaveCount(source.Files.Length);
        var serialized = System.Text.Json.JsonSerializer.Serialize(metadata, RepositoryPreparationJson.Default.RepositoryWorkspaceMetadata);
        serialized.Should().NotContain("export const").And.NotContain("existing test");
        RepositoryWorkspaceRules.Valid(metadata with { AllowedPaths = [.. metadata.AllowedPaths, "SRC/EXAMPLE.js"] }).Should().BeFalse();
        RepositoryWorkspaceRules.Valid(metadata with { Files = [metadata.Files[0], metadata.Files[0]] }).Should().BeFalse();
    }

    [Theory]
    [InlineData("../outside")]
    [InlineData("/absolute")]
    [InlineData("src/../outside")]
    [InlineData("src\\outside")]
    [InlineData(".git/config")]
    [InlineData("src/.env")]
    [InlineData("src//file")]
    [InlineData("src/file\n.js")]
    public void Nonportable_hidden_or_traversing_paths_are_refused(string path)
    {
        var source = Source() with { AllowedPaths = [path] };
        Action validate = () => RepositorySnapshot.Digest(source);
        validate.Should().Throw<InvalidDataException>();
    }

    [Fact]
    public void Source_digest_is_order_independent_but_binds_identity_revision_paths_contents_and_recipe()
    {
        var source = Source();
        var digest = RepositorySnapshot.Digest(source);
        RepositorySnapshot.Digest(source with { AllowedPaths = source.AllowedPaths.Reverse().ToArray(), Files = source.Files.Reverse().ToArray() })
            .Should().Be(digest);
        RepositorySourceSnapshot[] changed = [source with { BaseRevision = new string('c', 40) },
            source with { RepositoryId = 42 }, source with { WorkspaceId = Guid.NewGuid() },
            source with { TestRecipeSha256 = new string('c', 64) }, source with { TestRecipeId = "other-v1" },
            source with { AllowedPaths = [.. source.AllowedPaths, "src/other.js"] },
            source with { Files = [source.Files[0] with { Content = "different" }, source.Files[1]] }];
        changed.Should().OnlyContain(value => RepositorySnapshot.Digest(value) != digest);
    }

    [Fact]
    public void Enrolled_paths_cannot_alias_by_case_or_collide_with_directories()
    {
        var source = Source();
        Action caseAlias = () => RepositorySnapshot.Validate(source with { AllowedPaths = [.. source.AllowedPaths, "SRC/EXAMPLE.js"] });
        Action directoryAlias = () => RepositorySnapshot.Validate(source with { AllowedPaths = [.. source.AllowedPaths, "src"] });
        caseAlias.Should().Throw<InvalidDataException>();
        directoryAlias.Should().Throw<InvalidDataException>();
    }

    [Fact]
    public void Content_bound_counts_utf8_bytes_and_rejects_invalid_unicode_and_nul()
    {
        RepositorySnapshot.ContentBytes(new string('é', 8192)).Should().Be(16384);
        Action tooLarge = () => RepositorySnapshot.ContentBytes(new string('é', 8193));
        Action invalid = () => RepositorySnapshot.ContentBytes("\ud800");
        Action binary = () => RepositorySnapshot.ContentBytes("hello\0world");
        tooLarge.Should().Throw<InvalidDataException>();
        invalid.Should().Throw<InvalidDataException>();
        binary.Should().Throw<InvalidDataException>();
    }

    [Fact]
    public void Unenrolled_duplicate_or_excessive_files_are_refused()
    {
        var source = Source();
        Action outside = () => RepositorySnapshot.Validate(source with { Files = [new("src/secret.js", "private")] });
        Action duplicate = () => RepositorySnapshot.Validate(source with { Files = [source.Files[0], source.Files[0]] });
        Action excessive = () => RepositorySnapshot.Validate(source with { AllowedPaths = Enumerable.Range(0, 33).Select(i => "file" + i).ToArray() });
        outside.Should().Throw<InvalidDataException>();
        duplicate.Should().Throw<InvalidDataException>();
        excessive.Should().Throw<InvalidDataException>();
    }
}
