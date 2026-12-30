using System.Runtime.Versioning;
using System.Diagnostics;
using System.Text.Json;
using DomusMind.Node.Execution;

namespace DomusMind.Node.Tests.Execution;

[SupportedOSPlatform("linux")]
public sealed class ExecutionJournalTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "domusmind-execution-" + Guid.NewGuid().ToString("N"));
    private readonly Guid _id = Guid.NewGuid();
    private static readonly string Digest = new('a', 64);
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 7, 0, 0, TimeSpan.Zero);
    private string DirectoryPath => Path.Combine(_root, _id.ToString("N"));

    [LinuxFact]
    public void Stop_proof_is_part_of_the_durable_event_identity_even_for_an_unknown_outcome()
    {
        using (var journal = ExecutionJournal.Open(_root, _id))
        {
            journal.Reserve(Digest, 1);
            journal.Append(1, ExecutionStage.Unknown, Now, processStopped: true);
        }
        using var reopened = ExecutionJournal.Open(_root, _id);
        reopened.ReadReceipts().Should().ContainSingle().Which.ProcessStopped.Should().BeTrue();
    }

    [LinuxFact]
    public void Reopening_an_intent_never_grants_another_launch_even_with_a_new_generation_or_specification()
    {
        using (var journal = ExecutionJournal.Open(_root, _id))
        {
            journal.Reserve(Digest, 1).Should().BeTrue();
            journal.Append(1, ExecutionStage.Starting, Now);
        }

        using var reopened = ExecutionJournal.Open(_root, _id);
        reopened.Reserve(new string('b', 64), 2).Should().BeFalse();
        reopened.ReadIntent().Should().Be(new ExecutionIntent(_id, Digest, 1));
        reopened.ReadReceipts().Should().ContainSingle().Which.Stage.Should().Be(ExecutionStage.Starting);
    }

    [LinuxFact]
    public void A_second_writer_is_refused_and_the_lock_is_released_on_disposal()
    {
        using (var writer = ExecutionJournal.Open(_root, _id))
        {
            var concurrent = () => ExecutionJournal.Open(_root, _id);
            concurrent.Should().Throw<IOException>();
        }

        using var next = ExecutionJournal.Open(_root, _id);
        next.Reserve(Digest, 1).Should().BeTrue();
    }

    [LinuxFlockFact]
    public async Task The_writer_lock_also_excludes_an_independent_process()
    {
        using (var journal = ExecutionJournal.Open(_root, _id))
        {
            (await TryIndependentLock()).Should().Be(1);
        }

        (await TryIndependentLock()).Should().Be(0);
    }

    private async Task<int> TryIndependentLock()
    {
        var start = new ProcessStartInfo("/usr/bin/flock") { UseShellExecute = false };
        start.ArgumentList.Add("--nonblock");
        start.ArgumentList.Add(Path.Combine(DirectoryPath, "writer.lock"));
        start.ArgumentList.Add("/usr/bin/true");
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Independent lock probe did not start.");
        await process.WaitForExitAsync();
        return process.ExitCode;
    }

    [LinuxFact]
    public void A_partial_intent_is_not_permission_to_launch_or_append()
    {
        using var journal = ExecutionJournal.Open(_root, _id);
        File.WriteAllText(Path.Combine(DirectoryPath, "intent.json"), "{");

        journal.Reserve(Digest, 1).Should().BeFalse();
        var append = () => journal.Append(1, ExecutionStage.Running, Now);
        append.Should().Throw<JsonException>();
    }

    [LinuxFact]
    public void An_outbox_without_its_intent_cannot_be_reserved_again()
    {
        using var journal = ExecutionJournal.Open(_root, _id);
        journal.Reserve(Digest, 1).Should().BeTrue();
        journal.Append(1, ExecutionStage.Starting, Now);
        File.Delete(Path.Combine(DirectoryPath, "intent.json"));

        var reserve = () => journal.Reserve(Digest, 2);
        reserve.Should().Throw<IOException>();
    }

    [LinuxFact]
    public void Numbered_events_and_acknowledgements_survive_reopening_without_discarding_history()
    {
        using (var journal = ExecutionJournal.Open(_root, _id))
        {
            journal.Reserve(Digest, 3).Should().BeTrue();
            journal.Append(3, ExecutionStage.Starting, Now).Sequence.Should().Be(1);
            journal.Append(4, ExecutionStage.Unknown, Now.AddSeconds(1)).Sequence.Should().Be(2);
            journal.Acknowledge(1);
        }

        using var reopened = ExecutionJournal.Open(_root, _id);
        reopened.ReadAcknowledged().Should().Be(1);
        reopened.ReadReceipts().Should().HaveCount(2);
        reopened.ReadReceipts().Where(r => r.Sequence > reopened.ReadAcknowledged())
            .Should().ContainSingle().Which.Stage.Should().Be(ExecutionStage.Unknown);
        reopened.Acknowledge(2);
        reopened.Acknowledge(2);
        reopened.ReadReceipts().Should().HaveCount(2);
    }

    [LinuxFact]
    public void Stale_generations_and_acknowledgements_outside_the_committed_prefix_are_refused()
    {
        using var journal = ExecutionJournal.Open(_root, _id);
        journal.Reserve(Digest, 2).Should().BeTrue();
        var stale = () => journal.Append(1, ExecutionStage.Running, Now);
        stale.Should().Throw<InvalidOperationException>();
        journal.Append(3, ExecutionStage.Running, Now);
        var older = () => journal.Append(2, ExecutionStage.Running, Now);
        older.Should().Throw<InvalidOperationException>();
        var futureAck = () => journal.Acknowledge(2);
        futureAck.Should().Throw<InvalidOperationException>();
        journal.Acknowledge(1);
        var olderAck = () => journal.Acknowledge(0);
        olderAck.Should().Throw<InvalidOperationException>();
    }

    [LinuxFact]
    public void A_missing_event_or_interrupted_atomic_write_requires_reconciliation()
    {
        using var journal = ExecutionJournal.Open(_root, _id);
        journal.Reserve(Digest, 1).Should().BeTrue();
        journal.Append(1, ExecutionStage.Starting, Now);
        journal.Append(1, ExecutionStage.Running, Now);
        File.Move(Path.Combine(DirectoryPath, "001.json"), Path.Combine(DirectoryPath, "write.tmp"));

        var read = () => journal.ReadReceipts();
        read.Should().Throw<IOException>();
        var append = () => journal.Append(2, ExecutionStage.Unknown, Now);
        append.Should().Throw<IOException>();
        journal.Reserve(Digest, 2).Should().BeFalse();
    }

    [LinuxFact]
    public void Capacity_refuses_further_events_and_preserves_every_unacknowledged_event()
    {
        using var journal = ExecutionJournal.Open(_root, _id);
        journal.Reserve(Digest, 1).Should().BeTrue();
        for (var i = 0; i < ExecutionJournal.MaximumReceipts; i++)
        {
            journal.Append(1, ExecutionStage.Running, Now);
        }

        var overflow = () => journal.Append(1, ExecutionStage.Unknown, Now);
        overflow.Should().Throw<InvalidOperationException>();
        journal.ReadAcknowledged().Should().Be(0);
        journal.ReadReceipts().Should().HaveCount(ExecutionJournal.MaximumReceipts);
    }

    [LinuxFact]
    public void State_and_files_are_private_and_a_shared_state_directory_is_refused()
    {
        using (var journal = ExecutionJournal.Open(_root, _id))
        {
            journal.Reserve(Digest, 1).Should().BeTrue();
            journal.Append(1, ExecutionStage.Starting, Now);
            File.GetUnixFileMode(_root).Should().Be(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            foreach (var file in Directory.GetFiles(DirectoryPath))
            {
                File.GetUnixFileMode(file).Should().Be(UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
        }

        File.SetUnixFileMode(_root, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead);
        var shared = () => ExecutionJournal.Open(_root, _id);
        shared.Should().Throw<IOException>();
    }

    [LinuxFact]
    public void A_symbolic_link_cannot_substitute_the_intent_or_execution_directory()
    {
        using (var journal = ExecutionJournal.Open(_root, _id))
        {
            File.CreateSymbolicLink(Path.Combine(DirectoryPath, "intent.json"), "/etc/passwd");
            journal.Reserve(Digest, 1).Should().BeFalse();
            var read = () => journal.ReadIntent();
            read.Should().Throw<IOException>();
        }

        Directory.Delete(DirectoryPath, recursive: true);
        Directory.CreateSymbolicLink(DirectoryPath, "/tmp");
        var linked = () => ExecutionJournal.Open(_root, _id);
        linked.Should().Throw<IOException>();
        Directory.Delete(DirectoryPath);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private class LinuxFactAttribute : FactAttribute
    {
        public LinuxFactAttribute()
        {
            if (!OperatingSystem.IsLinux())
            {
                Skip = "The durable journal qualifies Linux filesystem operations only.";
            }
        }
    }

    private sealed class LinuxFlockFactAttribute : LinuxFactAttribute
    {
        public LinuxFlockFactAttribute()
        {
            if (!File.Exists("/usr/bin/flock") || !File.Exists("/usr/bin/true"))
            {
                Skip = "The cross-process lock probe requires util-linux flock.";
            }
        }
    }
}
