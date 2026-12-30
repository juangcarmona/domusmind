using System.Formats.Tar;
using System.Text;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Execution;

/// <summary>Decode a bounded trusted collector transport; never extract untrusted tar paths onto the host.</summary>
public static class RepositoryArchive
{
    public const int MaximumArchiveBytes = 2 * 1024 * 1024;
    private static readonly UTF8Encoding Utf8 = new(false, true);

    public static RepositorySourceFile[] Read(ReadOnlyMemory<byte> archive, RepositorySourceSnapshot snapshot, Guid? executionId = null)
    {
        RepositorySnapshot.Validate(snapshot);
        if (archive.Length > MaximumArchiveBytes || archive.Length < 1024 || archive.Length % 512 != 0
            || archive.Span[^1024..].ContainsAnyExcept((byte)0))
            throw new InvalidDataException("Captured archive is unbounded or incomplete.");
        using var stream = new MemoryStream(archive.ToArray(), writable: false);
        using var reader = new TarReader(stream);
        List<RepositorySourceFile> files = [];
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var count = 0;
        var marked = false;
        TarEntry? entry;
        while ((entry = reader.GetNextEntry()) is not null)
        {
            if (++count > RepositoryPreparationProtocol.WorkspaceInodes) throw new InvalidDataException("Archive inode bound exceeded.");
            var path = entry.Name;
            if (path.StartsWith("./", StringComparison.Ordinal)) path = path[2..];
            if (executionId is { } expected && path == RepositoryPreparationProtocol.WorkspaceMarker)
            {
                if (marked || entry.EntryType is not (TarEntryType.RegularFile or TarEntryType.V7RegularFile)
                    || entry.Length != 97 || entry.DataStream is null) throw new InvalidDataException("Workspace marker differs.");
                var marker = new byte[97];
                entry.DataStream.ReadExactly(marker);
                string identity;
                try { identity = Utf8.GetString(marker); }
                catch (DecoderFallbackException ex) { throw new InvalidDataException("Workspace marker is not text.", ex); }
                if (identity != expected.ToString("N") + "|" + RepositorySnapshot.Digest(snapshot))
                    throw new InvalidDataException("Workspace identity differs.");
                marked = true;
                continue;
            }
            if (entry.EntryType == TarEntryType.Directory)
            {
                path = path.TrimEnd('/');
                if (path is "" or ".") continue;
                if (!RepositorySnapshot.SafeRelativePath(path)
                    || !snapshot.AllowedPaths.Any(file => file.StartsWith(path + "/", StringComparison.Ordinal)))
                    throw new InvalidDataException("Unexpected source directory.");
                continue;
            }
            if (entry.EntryType is not (TarEntryType.RegularFile or TarEntryType.V7RegularFile)
                || (entry.Mode & (UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute)) != 0
                || !snapshot.AllowedPaths.Contains(path, StringComparer.Ordinal) || !names.Add(path)
                || entry.Length > RepositoryPreparationProtocol.MaximumFileBytes || entry.Length > 0 && entry.DataStream is null)
                throw new InvalidDataException("Unexpected, linked, repeated or oversized captured source.");
            var bytes = new byte[checked((int)entry.Length)];
            entry.DataStream?.ReadExactly(bytes);
            string content;
            try { content = Utf8.GetString(bytes); }
            catch (DecoderFallbackException ex) { throw new InvalidDataException("Captured source is not UTF-8.", ex); }
            RepositorySnapshot.ContentBytes(content);
            files.Add(new(path, content));
        }
        if (executionId is not null && !marked) throw new InvalidDataException("Workspace was lost or never fully initialized.");
        if (archive.Span[(int)stream.Position..].ContainsAnyExcept((byte)0))
            throw new InvalidDataException("Unexpected data after the archive end marker.");
        return files.OrderBy(f => f.Path, StringComparer.Ordinal).ToArray();
    }
}
