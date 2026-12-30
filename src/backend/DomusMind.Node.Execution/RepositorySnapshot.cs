using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Execution;

/// <summary>Validates an enrolled export and binds every source, path and test input without relying on JSON ordering.</summary>
public static class RepositorySnapshot
{
    private static readonly UTF8Encoding Utf8 = new(false, true);

    public static string Digest(RepositorySourceSnapshot snapshot)
    {
        Validate(snapshot);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Add("domusmind-repository-source-v1");
        Add(snapshot.WorkspaceId.ToString("N"));
        Add(snapshot.RepositoryFullName);
        Add(snapshot.RepositoryId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Add(snapshot.BaseRevision); Add(snapshot.TestRecipeId); Add(snapshot.TestRecipeSha256);
        foreach (var path in snapshot.AllowedPaths.Order(StringComparer.Ordinal)) { Add("path"); Add(path); }
        foreach (var file in snapshot.Files.OrderBy(f => f.Path, StringComparer.Ordinal)) { Add("file"); Add(file.Path); Add(file.Content); }
        return Convert.ToHexStringLower(hash.GetHashAndReset());

        void Add(string value)
        {
            var bytes = Utf8.GetBytes(value);
            Span<byte> size = stackalloc byte[4];
            BinaryPrimitives.WriteInt32LittleEndian(size, bytes.Length);
            hash.AppendData(size); hash.AppendData(bytes);
        }
    }

    public static void Validate(RepositorySourceSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.Version != RepositoryPreparationProtocol.Version || snapshot.WorkspaceId == Guid.Empty
            || snapshot.RepositoryId <= 0 || !RepositoryWorkspaceRules.RepositoryName(snapshot.RepositoryFullName)
            || !Hex(snapshot.BaseRevision, 40) || !Hex(snapshot.TestRecipeSha256, 64)
            || !RepositoryWorkspaceRules.SafeSegment(snapshot.TestRecipeId) || snapshot.TestRecipeId.Length > 80
            || snapshot.AllowedPaths is not { Length: > 0 and <= RepositoryPreparationProtocol.MaximumFiles }
            || snapshot.Files is not { Length: > 0 and <= RepositoryPreparationProtocol.MaximumFiles })
            throw new InvalidDataException("Invalid repository enrollment.");
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in snapshot.AllowedPaths)
            if (!SafeRelativePath(path) || !paths.Add(path)) throw new InvalidDataException("Invalid or conflicting allowed source path.");
        var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var total = 0;
        foreach (var file in snapshot.Files)
        {
            if (file is null || !snapshot.AllowedPaths.Contains(file.Path, StringComparer.Ordinal) || !files.Add(file.Path))
                throw new InvalidDataException("Source is outside the enrolled paths.");
            total += ContentBytes(file.Content);
        }
        if (total > RepositoryPreparationProtocol.MaximumSourceBytes) throw new InvalidDataException("Source exceeds its bound.");
        foreach (var path in paths)
            if (paths.Any(other => !StringComparer.OrdinalIgnoreCase.Equals(path, other)
                && other.StartsWith(path + "/", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("A source path cannot also be a directory.");
    }

    public static int ContentBytes(string content)
    {
        if (content is null || content.Contains('\0')) throw new InvalidDataException("Invalid source text.");
        try
        {
            var length = Utf8.GetByteCount(content);
            if (length > RepositoryPreparationProtocol.MaximumFileBytes) throw new InvalidDataException("Source file exceeds its byte bound.");
            return length;
        }
        catch (EncoderFallbackException ex) { throw new InvalidDataException("Source must be valid UTF-8 text.", ex); }
    }

    public static bool SafeRelativePath(string? path) => RepositoryWorkspaceRules.SafeRelativePath(path);
    public static bool Hex(string? value, int length) => RepositoryWorkspaceRules.Hex(value, length);

    public static RepositoryWorkspaceMetadata Metadata(RepositorySourceSnapshot snapshot) => new(
        snapshot.Version, snapshot.WorkspaceId, snapshot.RepositoryFullName, snapshot.RepositoryId, snapshot.BaseRevision,
        Digest(snapshot), snapshot.TestRecipeId, snapshot.TestRecipeSha256, [.. snapshot.AllowedPaths],
        snapshot.Files.Select(file => new RepositoryFileIdentity(file.Path,
            Convert.ToHexStringLower(SHA256.HashData(Utf8.GetBytes(file.Content))))).ToArray());
}
