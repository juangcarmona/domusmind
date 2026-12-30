using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

/// <summary>Only fixed preparation commands for the authenticated node peer. No executable, path or test argument is accepted.</summary>
[SupportedOSPlatform("linux")]
internal static class RepositoryLauncher
{
    internal static async Task HandleAsync(LauncherConfiguration config, ExecutionChannel channel, LocalExecutionMessage message, CancellationToken ct)
    {
        if (message.Version != 1 || message.Profile != RepositoryPreparationProtocol.Profile) return;
        var journalRoot = Path.Combine(config.StateDirectory, "journal");
        ExecutionDirectory.EnsurePrivate(journalRoot);
        var count = Directory.EnumerateDirectories(journalRoot).Take(33).Count();
        if (message.Kind == "availability" && message.ExecutionId == Guid.Empty && message.Generation == 0 && Empty(message))
        {
            var installation = RepositoryInstallation.Load(config);
            var ready = installation is not null && count < 32 && RepositoryCustody.Retained(config) < RepositoryPreparationProtocol.MaximumRetained
                && await LauncherReadiness.CheckAsync(config, ct, RepositoryPreparationProtocol.RuntimeImage);
            var availability = new RepositoryLauncherAvailability(ready,
                ready ? RepositorySnapshot.Metadata(installation!.Source) : null, ready ? installation!.RuntimeSha256 : "");
            await Reply(channel, message with { Ready = ready, Body = JsonSerializer.Serialize(availability,
                RepositoryPreparationJson.Default.RepositoryLauncherAvailability) }, ct);
            return;
        }
        if (message.ExecutionId == Guid.Empty || message.Generation <= 0) return;
        if (message.Kind == "acknowledge-capture" && RepositoryWorkspaceRules.Hex(message.Body, 64) && Empty(message with { Body = null }))
        {
            if (!Directory.Exists(Path.Combine(journalRoot, message.ExecutionId.ToString("N")))) return;
            using var journal = ExecutionJournal.Open(journalRoot, message.ExecutionId);
            if (journal.ReadIntent()?.Generation != message.Generation) return;
            await RepositoryCleanup.ReleaseAsync(config, message.ExecutionId, message.Body!, ct);
            await Reply(channel, message with { Kind = "capture-acknowledged", ProcessStopped = true }, ct);
            return;
        }
        if (message.Kind is "recover" or "artifact" && Empty(message))
        {
            if (count >= 32 && !Directory.Exists(Path.Combine(journalRoot, message.ExecutionId.ToString("N")))) return;
            using var journal = ExecutionJournal.Open(journalRoot, message.ExecutionId);
            journal.Reserve(new string('0', 64), message.Generation);
            if (journal.ReadIntent()?.Generation != message.Generation) return;
            if (message.Kind == "artifact") { await ArtifactAsync(config, channel, message, ct); return; }
            var stopped = await RepositoryRecovery.StopAsync(config, message.ExecutionId, ct);
            string? captured = null;
            if (stopped)
            {
                try { captured = await RepositoryRecovery.CaptureAsync(config, message.ExecutionId, null, ct); }
                catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { }
            }
            await Reply(channel, message with { Kind = "recovered", State = "Unknown", ProcessStopped = stopped, Body = captured }, ct);
            return;
        }
        if (!Start(message, out var binding)) return;
        var source = RepositoryInstallation.Load(config);
        if (source is null || !source.Matches(binding) || count >= 32
            || RepositoryCustody.Retained(config) >= RepositoryPreparationProtocol.MaximumRetained)
        {
            if (count < 32 || Directory.Exists(Path.Combine(journalRoot, message.ExecutionId.ToString("N"))))
            {
                using var journal = ExecutionJournal.Open(journalRoot, message.ExecutionId);
                journal.Reserve(message.SpecificationDigest!, message.Generation);
            }
            var stopped = await RepositoryRecovery.StopAsync(config, message.ExecutionId, ct);
            await Reply(channel, message with { Kind = "refused", State = stopped ? "Refused" : "Unknown", Question = null, Body = null,
                SpecificationDigest = null, LeaseMilliseconds = null, ProcessStopped = stopped }, ct);
            return;
        }
        await LauncherSession.RunAsync(config, channel, message, ct, source);
    }

    internal static bool Start(LocalExecutionMessage m, out RepositoryLauncherBinding? binding)
    {
        binding = null;
        if (m.Version != 1 || m.Profile != RepositoryPreparationProtocol.Profile || m.ExecutionId == Guid.Empty || m.Generation <= 0
            || m.Kind != "start" || m.SpecificationDigest is not { Length: 64 } digest || !RepositoryWorkspaceRules.Hex(digest, 64)
            || m.Question is not { Length: > 0 and <= 4096 } || m.LeaseMilliseconds is not (> 0 and <= 15000)
            || m.Body is not { Length: > 0 and <= 2048 } || m.Evidence is not null || m.CallId is not null
            || m.StatusCode is not null || m.Ready is not null || m.ProcessStopped is not null || m.State is not null) return false;
        try { binding = JsonSerializer.Deserialize(m.Body, RepositoryPreparationJson.Default.RepositoryLauncherBinding); }
        catch (JsonException) { return false; }
        return binding is not null && binding.WorkspaceId != Guid.Empty && RepositoryWorkspaceRules.Hex(binding.SourceSha256, 64)
            && RepositoryWorkspaceRules.Hex(binding.RuntimeSha256, 64);
    }

    private static async Task ArtifactAsync(LauncherConfiguration config, ExecutionChannel channel, LocalExecutionMessage m, CancellationToken ct)
    {
        var path = Path.Combine(FixedContainerPlan.DirectoryPath(config, m.ExecutionId), "artifact.json");
        if (!File.Exists(path)) { await Reply(channel, m with { Kind = "artifact-unavailable", State = "Unknown" }, ct); return; }
        var bytes = RepositoryInstallation.ReadBounded(path, RepositoryPreparationProtocol.MaximumArtifactBytes);
        var header = new RepositoryArtifactHeader(bytes.Length, Convert.ToHexStringLower(SHA256.HashData(bytes)));
        await Reply(channel, m with { Kind = "artifact", Body = JsonSerializer.Serialize(header, RepositoryPreparationJson.Default.RepositoryArtifactHeader) }, ct);
        for (var offset = 0; offset < bytes.Length; offset += RepositoryPreparationProtocol.ArtifactChunkBytes)
            await channel.WriteAsync(bytes.AsMemory(offset, Math.Min(RepositoryPreparationProtocol.ArtifactChunkBytes, bytes.Length - offset)).ToArray(), ct);
    }

    private static bool Empty(LocalExecutionMessage m) => m.SpecificationDigest is null && m.Question is null && m.Evidence is null
        && m.LeaseMilliseconds is null && m.CallId is null && m.StatusCode is null && m.Body is null && m.Ready is null
        && m.ProcessStopped is null && m.State is null;
    private static Task Reply(ExecutionChannel c, LocalExecutionMessage m, CancellationToken ct) =>
        c.WriteAsync(JsonSerializer.SerializeToUtf8Bytes(m, LocalExecutionJson.Default.LocalExecutionMessage), ct);
}
