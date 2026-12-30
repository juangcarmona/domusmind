namespace DomusMind.Node.Protocol;

/// <summary>Portable closed enrollment metadata shared by the Core and native node; it grants no access.</summary>
public static class RepositoryWorkspaceRules
{
    public static bool SafeRelativePath(string? path) => path is { Length: > 0 and <= 120 }
        && path.Split('/').All(SafeSegment);
    public static bool SafeSegment(string? value) => value is { Length: > 0 } && value[0] != '.'
        && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or '.');
    public static bool RepositoryName(string? value) => value is { Length: > 0 and <= 160 }
        && value.Split('/') is [var owner, var repository] && SafeSegment(owner) && SafeSegment(repository);
    public static bool Hex(string? value, int length) => value is not null && value.Length == length
        && value.All(c => char.IsAsciiDigit(c) || c is >= 'a' and <= 'f');

    public static bool Valid(RepositoryWorkspaceMetadata? value)
    {
        if (value is null || value.Version != RepositoryPreparationProtocol.Version || value.WorkspaceId == Guid.Empty
            || value.RepositoryId <= 0 || !RepositoryName(value.RepositoryFullName) || !Hex(value.BaseRevision, 40)
            || !Hex(value.SourceSha256, 64) || !Hex(value.TestRecipeSha256, 64) || !SafeSegment(value.TestRecipeId)
            || value.TestRecipeId.Length > 80 || value.AllowedPaths is not { Length: > 0 and <= RepositoryPreparationProtocol.MaximumFiles }
            || value.Files is not { Length: > 0 and <= RepositoryPreparationProtocol.MaximumFiles }) return false;
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in value.AllowedPaths)
            if (!SafeRelativePath(path) || !paths.Add(path)) return false;
        foreach (var path in paths)
            if (paths.Any(other => !StringComparer.OrdinalIgnoreCase.Equals(path, other)
                && other.StartsWith(path + "/", StringComparison.OrdinalIgnoreCase))) return false;
        var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        return value.Files.All(file => file is not null && Hex(file.Sha256, 64)
            && value.AllowedPaths.Contains(file.Path, StringComparer.Ordinal) && files.Add(file.Path));
    }
}
