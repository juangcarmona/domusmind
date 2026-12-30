using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Execution;

/// <summary>Build review evidence from a trusted collector's actual files, never a model-supplied patch.</summary>
public static class RepositoryArtifact
{
    public static RepositoryPreparationArtifact Capture(Guid executionId, RepositorySourceSnapshot snapshot,
        string confirmedSourceSha256, IReadOnlyList<RepositorySourceFile> capturedFiles, PreparationTestObservation test,
        string? unverifiedEngineClaims)
    {
        if (executionId == Guid.Empty || RepositorySnapshot.Digest(snapshot) != confirmedSourceSha256)
            throw new InvalidDataException("Preparation source differs from the confirmed source.");
        if (capturedFiles.Count > RepositoryPreparationProtocol.MaximumFiles)
            throw new InvalidDataException("Captured file count exceeds its bound.");
        if (test is null || test.RecipeSha256 != snapshot.TestRecipeSha256 || !ValidTest(test))
            throw new InvalidDataException("Test evidence is not bound to the confirmed recipe.");
        if (unverifiedEngineClaims is not null) RepositorySnapshot.ContentBytes(unverifiedEngineClaims);
        var captured = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var file in capturedFiles)
        {
            if (file is null || !snapshot.AllowedPaths.Contains(file.Path, StringComparer.Ordinal)
                || !captured.TryAdd(file.Path, file.Content)) throw new InvalidDataException("Captured file is unexpected or repeated.");
            RepositorySnapshot.ContentBytes(file.Content);
        }
        var before = snapshot.Files.ToDictionary(f => f.Path, f => f.Content, StringComparer.Ordinal);
        List<PreparedFileChange> changes = [];
        List<string> untracked = [];
        foreach (var path in snapshot.AllowedPaths.Order(StringComparer.Ordinal))
        {
            var existed = before.TryGetValue(path, out var original);
            var exists = captured.TryGetValue(path, out var prepared);
            if (exists && !existed) untracked.Add(path);
            if (existed == exists && original == prepared) continue;
            changes.Add(new(path, !existed ? "added" : !exists ? "deleted" : "modified",
                existed ? Hash(original!) : null, exists ? Hash(prepared!) : null, original, prepared));
        }
        return new(RepositoryPreparationProtocol.Version, executionId, snapshot.WorkspaceId, snapshot.RepositoryFullName,
            snapshot.RepositoryId, snapshot.BaseRevision, confirmedSourceSha256, RepositoryPreparationProtocol.Profile,
            snapshot.AllowedPaths.Order(StringComparer.Ordinal).ToArray(), changes.ToArray(), untracked.ToArray(), test, unverifiedEngineClaims);
    }

    public static string Digest(RepositoryPreparationArtifact artifact) => Convert.ToHexStringLower(SHA256.HashData(
        JsonSerializer.SerializeToUtf8Bytes(artifact, RepositoryPreparationJson.Default.RepositoryPreparationArtifact)));

    private static string Hash(string content) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content)));

    private static bool ValidTest(PreparationTestObservation test) => test.Outcome switch
    {
        "not-run" => test.ExitCode is null && test.StartedAt is null && test.FinishedAt is null && test.OutputSha256 is null && test.Command is null,
        "unknown" => test.ExitCode is null && test.FinishedAt is null && test.OutputSha256 is null
            && (test.Command is null || test.Command == RepositoryPreparationProtocol.TestCommand),
        "exited" => test.ExitCode is >= 0 and <= 255 && test.StartedAt is not null && test.FinishedAt >= test.StartedAt
            && RepositorySnapshot.Hex(test.OutputSha256, 64) && test.Command == RepositoryPreparationProtocol.TestCommand,
        _ => false
    };
}
