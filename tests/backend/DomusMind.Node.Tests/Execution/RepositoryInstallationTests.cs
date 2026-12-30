using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Executor;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Tests.Execution;

[SupportedOSPlatform("linux")]
public sealed class RepositoryInstallationTests : IDisposable
{
    private readonly string root = Path.Combine("/tmp", "dm661-install-" + Guid.NewGuid().ToString("N"));
    private RepositorySourceSnapshot source = null!;
    private LauncherConfiguration config = null!;

    private void Setup()
    {
        ExecutionDirectory.EnsurePrivate(root);
        var recipe = Encoding.UTF8.GetBytes("import assert from 'node:assert/strict'; assert.equal(1,1);\n");
        source = RepositorySnapshotTests.Source() with { TestRecipeSha256 = Convert.ToHexStringLower(SHA256.HashData(recipe)) };
        Write("recipe.mjs", recipe);
        Write("source.json", JsonSerializer.SerializeToUtf8Bytes(source, RepositoryPreparationJson.Default.RepositorySourceSnapshot));
        config = new(1, true, 1234, Path.Combine(root, "control.sock"), root, "/installed/engine", "/installed/worker",
            new string('a', 64), "/run/capacity.json", "/installed/guard",
            new(1, true, source.WorkspaceId, Guid.NewGuid(), Path.Combine(root, "source.json"), Path.Combine(root, "recipe.mjs")));
    }

    [LinuxFact]
    public void Runtime_identity_binds_source_recipe_worker_and_administrator_revision()
    {
        Setup();
        config.Repository!.Valid().Should().BeTrue();
        UnixFileOwnership.IsAdministratorFile(config.Repository.SourceFile, UnixPeerIdentity.CurrentUserId, false).Should().BeTrue("the source fixture must meet real ownership checks");
        UnixFileOwnership.IsAdministratorFile(config.Repository.TestRecipeFile, UnixPeerIdentity.CurrentUserId, false).Should().BeTrue("the recipe fixture must meet real ownership checks");
        var roundTrip = JsonSerializer.Deserialize(RepositoryInstallation.ReadBounded(config.Repository.SourceFile, 4 * 1024 * 1024),
            RepositoryPreparationJson.Default.RepositorySourceSnapshot)!;
        RepositorySnapshot.Digest(roundTrip).Should().Be(RepositorySnapshot.Digest(source));
        Convert.ToHexStringLower(SHA256.HashData(RepositoryInstallation.ReadBounded(config.Repository.TestRecipeFile, 65536)))
            .Should().Be(source.TestRecipeSha256);
        var installed = RepositoryInstallation.Load(config)!;
        installed.Should().NotBeNull();
        installed.SourceSha256.Should().Be(RepositorySnapshot.Digest(source));
        installed.Matches(new(source.WorkspaceId, installed.SourceSha256, installed.RuntimeSha256)).Should().BeTrue();
        installed.Matches(new(source.WorkspaceId, installed.SourceSha256, new string('f', 64))).Should().BeFalse();
        RepositoryInstallation.Load(config with { WorkerSha256 = new string('b', 64) })!.RuntimeSha256.Should().NotBe(installed.RuntimeSha256);
        RepositoryInstallation.Load(config with { Repository = config.Repository! with { Revision = Guid.NewGuid() } })!.RuntimeSha256.Should().NotBe(installed.RuntimeSha256);
        source = source with { BaseRevision = new string('c', 40) };
        Write("source.json", JsonSerializer.SerializeToUtf8Bytes(source, RepositoryPreparationJson.Default.RepositorySourceSnapshot));
        RepositoryInstallation.Load(config)!.RuntimeSha256.Should().NotBe(installed.RuntimeSha256);
    }

    [LinuxFact]
    public void A_changed_or_writable_recipe_and_wrong_workspace_cannot_be_enrolled()
    {
        Setup();
        RepositoryInstallation.Load(config with { Repository = config.Repository! with { WorkspaceId = Guid.NewGuid() } }).Should().BeNull();
        File.SetUnixFileMode(Path.Combine(root, "recipe.mjs"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupWrite);
        RepositoryInstallation.Load(config).Should().BeNull();
        Write("recipe.mjs", Encoding.UTF8.GetBytes("a different unreviewed recipe"));
        RepositoryInstallation.Load(config).Should().BeNull();
    }

    [LinuxFact]
    public void Missing_or_disabled_preparation_keeps_the_existing_diagnosis_configuration_compatible()
    {
        Setup();
        RepositoryInstallation.Load(config with { Repository = null }).Should().BeNull();
        RepositoryInstallation.Load(config with { Repository = config.Repository! with { Enabled = false } }).Should().BeNull();
        RepositoryInstallation.Load(config with { Enabled = false }).Should().BeNull();
    }

    private void Write(string name, byte[] bytes)
    {
        var path = Path.Combine(root, name);
        File.WriteAllBytes(path, bytes);
        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }

    public void Dispose() { if (Directory.Exists(root)) Directory.Delete(root, recursive: true); }
    private sealed class LinuxFactAttribute : FactAttribute
    {
        public LinuxFactAttribute() { if (!OperatingSystem.IsLinux()) Skip = "Linux ownership checks."; }
    }

}
