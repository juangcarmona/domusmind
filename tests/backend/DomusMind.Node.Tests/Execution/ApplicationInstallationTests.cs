using System.Runtime.Versioning;
using DomusMind.Node.Execution;
using DomusMind.Node.Executor;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Tests.Execution;

public sealed class ApplicationFileFactAttribute : FactAttribute
{
    public ApplicationFileFactAttribute() { if (!OperatingSystem.IsLinux()) Skip = "The enrolled file boundary uses Linux statx and xattrs."; }
}

[SupportedOSPlatform("linux")]
public sealed class ApplicationInstallationTests
{
    [ApplicationFileFact]
    public async Task Missing_durable_receipt_after_a_real_effect_recovers_as_unknown_even_when_the_bytes_match()
    {
        using var fixture = new Target();
        var installation = ApplicationInstallation.Load(fixture.Config)!;
        var (artifact, binding) = Prepare(installation);
        var id = Guid.NewGuid();
        await ApplicationRecords.IntentAsync(fixture.Config, new(1, id, 1, new string('a', 64), binding, installation.Target, DateTimeOffset.UtcNow), default);
        var effect = await ApplicationFileReplace.RunAsync(fixture.Config, installation, id, 1, binding, artifact, () => true, default);
        effect.Outcome.Should().Be("applied");
        // Cut point: the target changed, but the caller never persisted the effect's receipt.
        var writtenAt = File.GetLastWriteTimeUtc(fixture.File);
        var recovered = await ApplicationRecords.RecoverAsync(fixture.Config, id, default);
        recovered!.Outcome.Should().Be("unknown");
        recovered.ObservedSha256.Should().Be(binding.AfterSha256);
        (await ApplicationRecords.RecoverAsync(fixture.Config, id, default)).Should().Be(recovered);
        File.GetLastWriteTimeUtc(fixture.File).Should().Be(writtenAt);
        File.ReadAllText(fixture.File).Should().Be("export const value = 2;\n");
    }

    [ApplicationFileFact]
    public async Task Durable_receipts_cannot_change_or_bind_a_different_artifact()
    {
        using var fixture = new Target();
        var installation = ApplicationInstallation.Load(fixture.Config)!;
        var (artifact, binding) = Prepare(installation);
        var id = Guid.NewGuid();
        await ApplicationRecords.IntentAsync(fixture.Config, new(1, id, 1, new string('a', 64), binding, installation.Target, DateTimeOffset.UtcNow), default);
        var effect = await ApplicationFileReplace.RunAsync(fixture.Config, installation, id, 1, binding, artifact, () => true, default);
        await FluentActions.Awaiting(() => ApplicationRecords.ReceiptAsync(fixture.Config, effect with { ArtifactSha256 = new string('f', 64) }, default))
            .Should().ThrowAsync<InvalidDataException>();
        await ApplicationRecords.ReceiptAsync(fixture.Config, effect, default);
        await ApplicationRecords.ReceiptAsync(fixture.Config, effect, default);
        await FluentActions.Awaiting(() => ApplicationRecords.ReceiptAsync(fixture.Config, effect with { Outcome = "unknown" }, default))
            .Should().ThrowAsync<IOException>();
        ApplicationRecords.Receipt(fixture.Config, id).Should().Be(effect);
    }

    [ApplicationFileFact]
    public async Task The_fixed_replacement_changes_only_the_enrolled_file_and_observes_its_after_state()
    {
        using var fixture = new Target();
        var installation = ApplicationInstallation.Load(fixture.Config)!;
        var (artifact, binding) = Prepare(installation);
        var result = await ApplicationFileReplace.RunAsync(fixture.Config, installation, Guid.NewGuid(), 1, binding, artifact, () => true, default);
        result.Outcome.Should().Be("applied");
        RepositoryApplicationRules.Receipt(result).Should().BeTrue();
        File.ReadAllText(fixture.File).Should().Be("export const value = 2;\n");
        Directory.GetFiles(installation.StagingDirectory).Should().BeEmpty();
        File.ReadAllText(Path.Combine(fixture.Root, ".git", "HEAD")).Should().Be(new string('b', 40) + "\n");
    }

    [ApplicationFileFact]
    public async Task Changed_contents_or_missing_commit_authority_cannot_overwrite_the_target()
    {
        using var fixture = new Target();
        var installation = ApplicationInstallation.Load(fixture.Config)!;
        var (artifact, binding) = Prepare(installation);
        (await ApplicationFileReplace.RunAsync(fixture.Config, installation, Guid.NewGuid(), 1, binding, artifact, () => false, default))
            .Outcome.Should().Be("refused");
        File.WriteAllText(fixture.File, "export const value = 3;\n");
        (await ApplicationFileReplace.RunAsync(fixture.Config, installation, Guid.NewGuid(), 1, binding, artifact, () => true, default))
            .Outcome.Should().Be("refused");
        File.ReadAllText(fixture.File).Should().Be("export const value = 3;\n");
    }

    [ApplicationFileFact]
    public async Task An_existing_pending_file_is_retained_and_never_treated_as_disposable_new_staging()
    {
        using var fixture = new Target();
        var installation = ApplicationInstallation.Load(fixture.Config)!;
        var (artifact, binding) = Prepare(installation);
        var id = Guid.NewGuid();
        var pending = Path.Combine(installation.StagingDirectory, id.ToString("N") + ".pending");
        File.WriteAllText(pending, "retained uncertain state");
        (await ApplicationFileReplace.RunAsync(fixture.Config, installation, id, 1, binding, artifact, () => true, default))
            .Outcome.Should().Be("refused");
        File.ReadAllText(pending).Should().Be("retained uncertain state");
        File.ReadAllText(fixture.File).Should().Be("export const value = 1;\n");
    }

    internal static (RepositoryPreparationArtifact Artifact, RepositoryApplicationBinding Binding) Prepare(ApplicationInstallation installation)
    {
        var source = new RepositorySourceSnapshot(1, Guid.NewGuid(), installation.Target.RepositoryFullName, installation.Target.RepositoryId,
            installation.Target.BaseRevision, "node-test-v1", new string('c', 64), [installation.Target.SourcePath],
            [new(installation.Target.SourcePath, "export const value = 1;\n")]);
        var now = DateTimeOffset.UtcNow;
        var artifact = RepositoryArtifact.Capture(Guid.NewGuid(), source, RepositorySnapshot.Digest(source),
            [new(installation.Target.SourcePath, "export const value = 2;\n")],
            new(source.TestRecipeSha256, "exited", 0, now, now.AddSeconds(1), new string('d', 64), RepositoryPreparationProtocol.TestCommand), null);
        return (artifact, new(artifact.ExecutionId, RepositoryArtifact.Digest(artifact), installation.Target.TargetId, installation.Target.Revision,
            installation.Target.RuntimeSha256, artifact.Changes[0].BeforeSha256!, artifact.Changes[0].AfterSha256!));
    }

    [ApplicationFileFact]
    public void Metadata_binds_the_admin_mapping_and_runtime_without_exposing_host_paths()
    {
        using var fixture = new Target();
        var first = ApplicationInstallation.Load(fixture.Config);
        first.Should().NotBeNull();
        RepositoryApplicationRules.Target(first!.Target).Should().BeTrue();
        var json = System.Text.Json.JsonSerializer.Serialize(first.Target, RepositoryApplicationJson.Default.RepositoryApplicationTarget);
        json.Should().NotContain(fixture.Root).And.NotContain("/tmp/");
        var changed = fixture.Config with { Application = fixture.Config.Application! with { Revision = Guid.NewGuid() } };
        ApplicationInstallation.Load(changed)!.Target.RuntimeSha256.Should().NotBe(first.Target.RuntimeSha256);
        File.WriteAllText(fixture.File, "export const value = 2;\n");
        var after = ApplicationInstallation.Load(fixture.Config)!;
        after.Target.CurrentSha256.Should().NotBe(first.Target.CurrentSha256);
        after.Target.RuntimeSha256.Should().Be(first.Target.RuntimeSha256, "producing new bytes does not change the enrolled operation identity");
    }

    [ApplicationFileFact]
    public void Changed_or_symbolic_head_permissions_and_file_symlinks_refuse_readiness()
    {
        using var fixture = new Target();
        File.WriteAllText(Path.Combine(fixture.Root, ".git", "HEAD"), "ref: refs/heads/main\n");
        ApplicationInstallation.Load(fixture.Config).Should().BeNull();
        File.WriteAllText(Path.Combine(fixture.Root, ".git", "HEAD"), new string('b', 40) + "\n");
        File.SetUnixFileMode(fixture.File, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        ApplicationInstallation.Load(fixture.Config).Should().BeNull();
        File.Delete(fixture.File);
        File.CreateSymbolicLink(fixture.File, "/etc/passwd");
        ApplicationInstallation.Load(fixture.Config).Should().BeNull();
    }

    [ApplicationFileFact]
    public void Absent_or_disabled_application_preserves_the_existing_launcher_configuration()
    {
        using var fixture = new Target();
        ApplicationInstallation.Load(fixture.Config with { Application = null }).Should().BeNull();
        ApplicationInstallation.Load(fixture.Config with { Application = fixture.Config.Application! with { Enabled = false } }).Should().BeNull();
        fixture.Config.Application!.Valid().Should().BeTrue();
    }

    internal sealed class Target : IDisposable
    {
        internal string Root { get; } = Path.Combine("/tmp", "dm662-target-" + Guid.NewGuid().ToString("N"));
        internal string File => Path.Combine(Root, "src", "example.mjs");
        internal LauncherConfiguration Config { get; }
        internal Target()
        {
            ExecutionDirectory.EnsurePrivate(Root);
            foreach (var path in new[] { Path.Combine(Root, ".git"), Path.Combine(Root, "src"),
                Path.Combine(Root, "src", RepositoryApplicationProtocol.StagingDirectoryName) }) ExecutionDirectory.EnsurePrivate(path);
            System.IO.File.WriteAllText(Path.Combine(Root, ".git", "HEAD"), new string('b', 40) + "\n");
            System.IO.File.SetUnixFileMode(Path.Combine(Root, ".git", "HEAD"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
            System.IO.File.WriteAllText(File, "export const value = 1;\n");
            System.IO.File.SetUnixFileMode(File, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
            Config = new(1, true, UnixPeerIdentity.CurrentUserId, Path.Combine(Root, "control.sock"), Root, "/unused/opencode", "/unused/worker",
                new string('a', 64), "/unused/capacity", "/unused/guard", Application: new(1, true, Guid.NewGuid(), Guid.NewGuid(), "Synthetic target",
                    Root, "src/example.mjs", "example/qualification", 1, new string('b', 40)));
        }
        public void Dispose() => Directory.Delete(Root, recursive: true);
    }
}
