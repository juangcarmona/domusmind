using System.Security.Cryptography;
using System.Text;

namespace DomusMind.Node.Protocol;

/// <summary>Validate bounded review data; it is never an instruction to apply source or execute a command.</summary>
public static class RepositoryArtifactRules
{
    private static readonly UTF8Encoding Utf8 = new(false, true);
    public static bool Valid(RepositoryPreparationArtifact? a)
    {
        if (a is null || a.Version != 1 || a.ExecutionId == Guid.Empty || a.WorkspaceId == Guid.Empty || a.RepositoryId <= 0
            || !RepositoryWorkspaceRules.RepositoryName(a.RepositoryFullName) || !RepositoryWorkspaceRules.Hex(a.BaseRevision, 40)
            || !RepositoryWorkspaceRules.Hex(a.SourceSha256, 64) || a.Profile != RepositoryPreparationProtocol.Profile
            || a.AllowedPaths is not { Length: > 0 and <= 32 } || a.Changes is not { Length: <= 32 }
            || a.UntrackedPaths is not { Length: <= 32 } || !ValidTest(a.Test) || a.UnverifiedEngineClaims is not null && !Text(a.UnverifiedEngineClaims)) return false;
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (a.AllowedPaths.Any(path => !RepositoryWorkspaceRules.SafeRelativePath(path) || !paths.Add(path))) return false;
        var changes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var c in a.Changes)
        {
            if (c is null || !a.AllowedPaths.Contains(c.Path, StringComparer.Ordinal) || !changes.Add(c.Path)) return false;
            if (c.Before is not null && (!Text(c.Before) || Hash(c.Before) != c.BeforeSha256)
                || c.After is not null && (!Text(c.After) || Hash(c.After) != c.AfterSha256)) return false;
            if (!(c.Kind switch
            {
                "added" => c.Before is null && c.BeforeSha256 is null && c.After is not null,
                "deleted" => c.Before is not null && c.After is null && c.AfterSha256 is null,
                "modified" => c.Before is not null && c.After is not null && c.Before != c.After,
                _ => false
            })) return false;
        }
        return a.UntrackedPaths.Order(StringComparer.Ordinal).SequenceEqual(
            a.Changes.Where(c => c.Kind == "added").Select(c => c.Path).Order(StringComparer.Ordinal), StringComparer.Ordinal);
    }

    public static bool ValidTest(PreparationTestObservation? t) => t is not null && RepositoryWorkspaceRules.Hex(t.RecipeSha256, 64) && (t.Outcome switch
    {
        "not-run" => t.ExitCode is null && t.StartedAt is null && t.FinishedAt is null && t.OutputSha256 is null && t.Command is null,
        "unknown" => t.ExitCode is null && t.FinishedAt is null && t.OutputSha256 is null && (t.Command is null || t.Command == RepositoryPreparationProtocol.TestCommand),
        "exited" => t.ExitCode is >= 0 and <= 255 && t.StartedAt is not null && t.FinishedAt >= t.StartedAt
            && RepositoryWorkspaceRules.Hex(t.OutputSha256, 64) && t.Command == RepositoryPreparationProtocol.TestCommand,
        _ => false
    });

    private static bool Text(string value)
    {
        try { return !value.Contains('\0') && Utf8.GetByteCount(value) <= RepositoryPreparationProtocol.MaximumFileBytes; }
        catch (EncoderFallbackException) { return false; }
    }
    private static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Utf8.GetBytes(value)));
}
