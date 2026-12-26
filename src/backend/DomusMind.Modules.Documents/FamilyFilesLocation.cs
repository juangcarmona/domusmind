using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.RegularExpressions;
using DomusMind.Modules.Documents.Contracts;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Documents;

internal sealed partial class FamilyFilesLocation(IOptions<DocumentPilotOptions> options)
{
    private const string StateFile = ".domusmind-family-files-path.json";
    internal static readonly string[] Directories = ["common", "input", "output", "users"];
    internal object Gate { get; } = new();
    private string? Mount => options.Value.FamilyFilesRoot;

    internal string? ActiveRoot()
    {
        lock (Gate)
        {
            if (Mount is not { } mount || !FamilyFileLayout.IsAvailable(mount))
                return null;
            try
            {
                var state = Read(mount);
                return state.Pending is null ? Path.Combine(mount, state.Folder) : null;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
            {
                return null;
            }
        }
    }

    internal (string Mount, string Folder)? Describe()
    {
        lock (Gate)
        {
            if (Mount is not { } mount)
                return null;
            var display = options.Value.FamilyFilesHostPath ?? mount;
            try
            {
                return (display, FamilyFileLayout.IsAvailable(mount) ? Read(mount).Folder : "");
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
            {
                return (display, "");
            }
        }
    }

    internal string? Prepare()
    {
        lock (Gate)
        {
            if (!OperatingSystem.IsLinux() || Mount is not { } mount || !FamilyFileLayout.IsAvailable(mount))
                return null;
            var state = Read(mount);
            if (state.Pending is not null)
                state = Complete(mount, state);
            return FamilyFileLayout.PrepareActive(Path.Combine(mount, state.Folder));
        }
    }

    internal void Relocate(string expectedFolder, string folder)
    {
        if (folder is null || expectedFolder is null || !IsValid(folder))
            throw new DocumentException(400, "family_storage_invalid_folder");

        lock (Gate)
        {
            if (!OperatingSystem.IsLinux() || Mount is not { } mount || !FamilyFileLayout.IsAvailable(mount))
                throw new DocumentException(503, "document_storage_unavailable");
            try
            {
                var current = Read(mount);
                if (current.Pending is not null || !string.Equals(current.Folder, expectedFolder, StringComparison.Ordinal))
                    throw new DocumentException(409, "family_storage_changed");
                if (string.Equals(current.Folder, folder, StringComparison.Ordinal))
                    return;
                var origin = Path.Combine(mount, current.Folder);
                var destination = Path.Combine(mount, folder);
                if (!PrivateDocumentVolume.IsPrivateRoot(origin) ||
                    Directories.Any(name => !PrivateDocumentVolume.IsPrivateRoot(Path.Combine(origin, name))))
                    throw new DocumentException(503, "document_storage_unavailable");

                if (folder.Length > 0 && File.Exists(destination))
                    throw new DocumentException(409, "family_storage_destination_occupied");
                if (Directory.Exists(destination) && (!PrivateDocumentVolume.IsPrivateRoot(destination) ||
                    (folder.Length > 0 && Directory.EnumerateFileSystemEntries(destination).Any()) ||
                    Directories.Any(name => Exists(Path.Combine(destination, name)))))
                    throw new DocumentException(409, "family_storage_destination_occupied");

                FamilyFileLayout.PrepareDirectory(destination);
                var pending = current with { Pending = folder };
                Write(mount, pending);
                Complete(mount, pending);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
            {
                throw new DocumentException(503, "document_storage_unavailable");
            }
        }
    }

    [SupportedOSPlatform("linux")]
    private static StoragePath Complete(string mount, StoragePath state)
    {
        var source = Path.Combine(mount, state.Folder);
        var target = Path.Combine(mount, state.Pending!);
        if (!PrivateDocumentVolume.IsPrivateRoot(source) || !PrivateDocumentVolume.IsPrivateRoot(target))
            throw new IOException("The family files location is unavailable.");

        // The journal remains pending until every directory is at the destination. On restart a completed move
        // has a missing source and a private destination; both present or both absent require operator recovery.
        foreach (var name in Directories)
        {
            var from = Path.Combine(source, name);
            var to = Path.Combine(target, name);
            if (PrivateDocumentVolume.IsPrivateRoot(from) && !Exists(to))
                Directory.Move(from, to);
            else if (Exists(from) || !PrivateDocumentVolume.IsPrivateRoot(to))
                throw new IOException("The family files relocation could not be reconciled.");
        }

        PrivateDocumentVolume.FlushDirectory(source);
        PrivateDocumentVolume.FlushDirectory(target);
        var finished = new StoragePath(state.Pending!, null);
        Write(mount, finished);
        return finished;
    }

    private static StoragePath Read(string mount)
    {
        var file = new FileInfo(Path.Combine(mount, StateFile));
        if (file.LinkTarget is not null)
            throw new IOException("The family files location cannot be a symbolic link.");
        if (!file.Exists)
            return new("", null);
        if (file.Length > 1024)
            throw new IOException("The family files location is invalid.");
        var state = JsonSerializer.Deserialize<StoragePath>(File.ReadAllText(file.FullName));
        if (state is null || state.Folder is null || !IsValid(state.Folder)
            || (state.Pending is { } pending && (!IsValid(pending) || pending == state.Folder)))
            throw new IOException("The family files location is invalid.");
        return state;
    }

    [SupportedOSPlatform("linux")]
    private static void Write(string mount, StoragePath state)
    {
        var temporary = Path.Combine(mount, $".family-files-path-{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temporary, new FileStreamOptions
            {
                Mode = FileMode.CreateNew, Access = FileAccess.Write,
                UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite,
            }))
            {
                JsonSerializer.Serialize(stream, state);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, Path.Combine(mount, StateFile), overwrite: true);
            PrivateDocumentVolume.FlushDirectory(mount);
        }
        finally { File.Delete(temporary); }
    }

    private static bool Exists(string path) => File.Exists(path) || Directory.Exists(path) || new FileInfo(path).LinkTarget is not null;
    private static bool IsValid(string folder) =>
        folder.Length == 0 || (FolderName().IsMatch(folder) && !Directories.Contains(folder, StringComparer.Ordinal));

    [GeneratedRegex(@"\A[a-z0-9][a-z0-9_-]{0,62}\z")]
    private static partial Regex FolderName();

    private sealed record StoragePath(string Folder, string? Pending);
}
