using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Executor;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Tests.Execution;

[SupportedOSPlatform("linux")]
public sealed class ApplicationLauncherTests
{
    [ApplicationFileFact]
    public void The_fixed_start_accepts_a_reference_but_no_question_path_command_or_model_authority()
    {
        using var fixture = new ApplicationInstallationTests.Target();
        var (_, binding) = ApplicationInstallationTests.Prepare(ApplicationInstallation.Load(fixture.Config)!);
        var valid = new LocalExecutionMessage(1, "start", Guid.NewGuid(), 1, RepositoryApplicationProtocol.Profile,
            new string('a', 64), LeaseMilliseconds: 15000,
            Body: JsonSerializer.Serialize(binding, RepositoryApplicationJson.Default.RepositoryApplicationBinding));
        ApplicationLauncher.Start(valid, out var decoded).Should().BeTrue();
        decoded.Should().Be(binding);
        foreach (var invalid in new[]
        {
            valid with { Question = "Run a shell" }, valid with { Evidence = [] }, valid with { LeaseMilliseconds = 15001 },
            valid with { SpecificationDigest = "invalid" }, valid with { CallId = 1 }, valid with { StatusCode = 200 },
            valid with { Ready = true }, valid with { State = "Succeeded" }, valid with { ProcessStopped = true },
            valid with { Body = valid.Body![..^1] + ",\"path\":\"/etc/passwd\"}" },
            valid with { Body = JsonSerializer.Serialize(binding with { ArtifactSha256 = "invalid" }, RepositoryApplicationJson.Default.RepositoryApplicationBinding) }
        }) ApplicationLauncher.Start(invalid, out _).Should().BeFalse();
    }

    [ApplicationFileFact]
    public void The_parent_must_have_a_successful_stopped_receipt_and_the_exact_private_artifact()
    {
        using var fixture = new ApplicationInstallationTests.Target();
        var (artifact, binding) = ApplicationInstallationTests.Prepare(ApplicationInstallation.Load(fixture.Config)!);
        ApplicationLauncher.Prepared(fixture.Config, binding).Should().BeNull();
        var directory = FixedContainerPlan.DirectoryPath(fixture.Config, artifact.ExecutionId);
        ExecutionDirectory.EnsurePrivate(directory);
        var path = Path.Combine(directory, "artifact.json");
        File.WriteAllBytes(path, JsonSerializer.SerializeToUtf8Bytes(artifact, RepositoryPreparationJson.Default.RepositoryPreparationArtifact));
        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        using (var journal = ExecutionJournal.Open(Path.Combine(fixture.Config.StateDirectory, "journal"), artifact.ExecutionId))
        {
            journal.Reserve(new string('c', 64), 1);
            journal.Append(1, ExecutionStage.Succeeded, DateTimeOffset.UtcNow, processStopped: false);
        }
        ApplicationLauncher.Prepared(fixture.Config, binding).Should().BeNull();
        using (var journal = ExecutionJournal.Open(Path.Combine(fixture.Config.StateDirectory, "journal"), artifact.ExecutionId))
            journal.Append(1, ExecutionStage.Succeeded, DateTimeOffset.UtcNow, processStopped: true);
        ApplicationLauncher.Prepared(fixture.Config, binding).Should().BeEquivalentTo(artifact);
        ApplicationLauncher.Prepared(fixture.Config, binding with { ArtifactSha256 = new string('f', 64) }).Should().BeNull();
    }

    [ApplicationFileFact]
    public async Task Unknown_blocks_the_target_revision_and_never_becomes_permission_to_retry()
    {
        using var fixture = new ApplicationInstallationTests.Target();
        var target = ApplicationInstallation.Load(fixture.Config)!.Target;
        var (_, binding) = ApplicationInstallationTests.Prepare(ApplicationInstallation.Load(fixture.Config)!);
        var id = Guid.NewGuid();
        ApplicationLauncher.Unresolved(fixture.Config, target).Should().BeFalse();
        using (var journal = ExecutionJournal.Open(ApplicationRecords.JournalRoot(fixture.Config), id)) journal.Reserve(new string('a', 64), 1);
        ApplicationLauncher.Unresolved(fixture.Config, target).Should().BeTrue();
        await ApplicationRecords.IntentAsync(fixture.Config, new(1, id, 1, new string('a', 64), binding, target, DateTimeOffset.UtcNow), default);
        await ApplicationRecords.RecoverAsync(fixture.Config, id, default);
        ApplicationLauncher.Unresolved(fixture.Config, target).Should().BeTrue();
        ApplicationLauncher.Unresolved(fixture.Config, target with { Revision = Guid.NewGuid() }).Should().BeFalse();
        using var replay = ExecutionJournal.Open(ApplicationRecords.JournalRoot(fixture.Config), id);
        replay.Reserve(new string('a', 64), 1).Should().BeFalse();
    }
}
