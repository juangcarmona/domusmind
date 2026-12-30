using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

/// <summary>Authenticated fixed commands only. Neither paths nor file contents are accepted from the peer.</summary>
[SupportedOSPlatform("linux")]
internal static class ApplicationLauncher
{
    internal static async Task HandleAsync(LauncherConfiguration config, ExecutionChannel channel, LocalExecutionMessage m, CancellationToken ct)
    {
        if (m.Version != 1 || m.Profile != RepositoryApplicationProtocol.Profile) return;
        var count = ApplicationRecords.Retained(config);
        if (m.Kind == "availability" && m.ExecutionId == Guid.Empty && m.Generation == 0 && Empty(m))
        {
            var target = ApplicationInstallation.Load(config);
            var ready = target is not null && count < RepositoryApplicationProtocol.MaximumRetained
                && !Unresolved(config, target.Target) && await LauncherReadiness.CheckApplicationAsync(config, ct);
            await Reply(channel, m with { Ready = ready, Body = ready
                ? JsonSerializer.Serialize(target!.Target, RepositoryApplicationJson.Default.RepositoryApplicationTarget) : null }, ct);
            return;
        }
        if (m.ExecutionId == Guid.Empty || m.Generation <= 0) return;
        var exists = Directory.Exists(Path.Combine(ApplicationRecords.JournalRoot(config), m.ExecutionId.ToString("N")));
        if (!exists && count >= RepositoryApplicationProtocol.MaximumRetained) return;
        if (m.Kind is "recover" or "receipt" && Empty(m))
        {
            using var journal = ExecutionJournal.Open(ApplicationRecords.JournalRoot(config), m.ExecutionId);
            // A cleanup-only reservation prevents a later start even if the original claim never reached Root.
            journal.Reserve(new string('0', 64), m.Generation);
            if (journal.ReadIntent()?.Generation != m.Generation) return;
            var refused = ApplicationRecords.Intent(config, m.ExecutionId) is null;
            if (refused && !ApplicationRecords.RefusedBeforeEffect(journal))
                journal.Append(m.Generation, ExecutionStage.Refused, DateTimeOffset.UtcNow, processStopped: true);
            var receipt = await ApplicationRecords.RecoverAsync(config, m.ExecutionId, ct);
            await Reply(channel, m with { Kind = "recovered", ProcessStopped = true, State = refused ? "Refused" : "Unknown", Body = receipt is null
                ? null : JsonSerializer.Serialize(receipt, RepositoryApplicationJson.Default.RepositoryApplicationReceipt) }, ct);
            return;
        }
        if (Start(m, out var binding)) await ApplicationSession.RunAsync(config, channel, m, binding!, ct);
    }

    internal static bool Start(LocalExecutionMessage m, out RepositoryApplicationBinding? binding)
    {
        binding = null;
        if (m.Version != 1 || m.Profile != RepositoryApplicationProtocol.Profile || m.Kind != "start"
            || m.ExecutionId == Guid.Empty || m.Generation <= 0 || !RepositoryWorkspaceRules.Hex(m.SpecificationDigest, 64)
            || m.LeaseMilliseconds is not (> 0 and <= 15000) || m.Body is not { Length: > 0 and <= 2048 }
            || !Empty(m with { SpecificationDigest = null, LeaseMilliseconds = null, Body = null })) return false;
        try { binding = JsonSerializer.Deserialize(m.Body, RepositoryApplicationJson.Default.RepositoryApplicationBinding); }
        catch (JsonException) { return false; }
        return RepositoryApplicationRules.Binding(binding);
    }

    internal static RepositoryPreparationArtifact? Prepared(LauncherConfiguration config, RepositoryApplicationBinding binding)
    {
        var parent = binding.PreparationExecutionId;
        var journalPath = Path.Combine(config.StateDirectory, "journal", parent.ToString("N"));
        var artifactPath = Path.Combine(FixedContainerPlan.DirectoryPath(config, parent), "artifact.json");
        if (!Directory.Exists(journalPath) || !File.Exists(artifactPath)
            || !UnixFileOwnership.IsAdministratorFile(artifactPath, UnixPeerIdentity.CurrentUserId, executable: false)) return null;
        using var journal = ExecutionJournal.Open(Path.Combine(config.StateDirectory, "journal"), parent);
        if (journal.ReadIntent() is null || journal.ReadReceipts().LastOrDefault() is not { Stage: ExecutionStage.Succeeded, ProcessStopped: true }) return null;
        var artifact = JsonSerializer.Deserialize(RepositoryInstallation.ReadBounded(artifactPath, RepositoryPreparationProtocol.MaximumArtifactBytes),
            RepositoryPreparationJson.Default.RepositoryPreparationArtifact);
        return RepositoryApplicationRules.Eligible(artifact) && artifact!.ExecutionId == parent
            && RepositoryArtifact.Digest(artifact) == binding.ArtifactSha256 ? artifact : null;
    }

    internal static bool Unresolved(LauncherConfiguration config, RepositoryApplicationTarget target, Guid? except = null)
    {
        var root = ApplicationRecords.JournalRoot(config);
        ExecutionDirectory.EnsurePrivate(root);
        foreach (var directory in Directory.EnumerateDirectories(root).Take(RepositoryApplicationProtocol.MaximumRetained + 1))
        {
            if (!Guid.TryParseExact(Path.GetFileName(directory), "N", out var id)) return true;
            if (id == except) continue;
            var intent = ApplicationRecords.Intent(config, id);
            if (intent is null)
            {
                using var journal = ExecutionJournal.Open(root, id);
                if (ApplicationRecords.RefusedBeforeEffect(journal)) continue;
                return true;
            }
            if (intent.Target.TargetId == target.TargetId && intent.Target.Revision == target.Revision
                && ApplicationRecords.Receipt(config, id) is not { Outcome: "applied" or "refused", OperationFinished: true }) return true;
        }
        return false;
    }

    private static bool Empty(LocalExecutionMessage m) => m.SpecificationDigest is null && m.Question is null && m.Evidence is null
        && m.LeaseMilliseconds is null && m.CallId is null && m.StatusCode is null && m.Body is null && m.Ready is null
        && m.ProcessStopped is null && m.State is null;
    internal static Task Reply(ExecutionChannel c, LocalExecutionMessage m, CancellationToken ct) =>
        c.WriteAsync(JsonSerializer.SerializeToUtf8Bytes(m, LocalExecutionJson.Default.LocalExecutionMessage), ct);
}
