using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Documents;

internal static partial class FamilyFileLayout
{
    internal const string MountMarker = ".domusmind-family-files";
    private const UnixFileMode PrivateDirectory =
        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    internal static string? Prepare(string root)
    {
        if (!OperatingSystem.IsLinux() || !IsAvailable(root))
            return null;

        return PrepareActive(root);
    }

    [System.Runtime.Versioning.SupportedOSPlatform("linux")]
    internal static string? PrepareActive(string root)
    {
        if (!PrivateDocumentVolume.IsPrivateRoot(root))
            return null;
        foreach (var name in FamilyFilesLocation.Directories)
            PrepareDirectory(Path.Combine(root, name));
        return Path.Combine(root, "users");
    }

    internal static void ReconcileMember(string users, HouseholdFileMember member)
    {
        if (!OperatingSystem.IsLinux())
            throw new PlatformNotSupportedException();

        var suffix = $"--{member.Id:N}";
        var destination = Path.Combine(users, DirectoryName(member.DisplayName) + suffix);
        var existing = Directory.EnumerateFileSystemEntries(users)
            .Where(path => Path.GetFileName(path).EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            .Take(2)
            .ToArray();

        if (existing.Length > 1)
            throw new IOException("More than one directory claims the same household member.");
        if (existing.Length == 0)
        {
            PrepareDirectory(destination);
            return;
        }

        var source = existing[0];
        if (!PrivateDocumentVolume.IsPrivateRoot(source))
            throw new IOException("The household member directory is unavailable.");
        if (string.Equals(source, destination, StringComparison.Ordinal))
            return;

        if (string.Equals(source, destination, StringComparison.OrdinalIgnoreCase))
        {
            // Both names can resolve to the same entry on a case-insensitive filesystem. Keeping the suffix lets
            // the next sweep recover the folder if the process stops after the first move.
            var intermediate = Path.Combine(users, $".rename-{Guid.NewGuid():N}{suffix}");
            Directory.Move(source, intermediate);
            source = intermediate;
        }
        Directory.Move(source, destination);
    }

    internal static bool IsAvailable(string root)
    {
        if (!OperatingSystem.IsLinux() || !Path.IsPathFullyQualified(root) || !PrivateDocumentVolume.IsPrivateRoot(root))
            return false;
        var marker = new FileInfo(Path.Combine(root, MountMarker));
        return marker.Exists && marker.LinkTarget is null;
    }

    [System.Runtime.Versioning.SupportedOSPlatform("linux")]
    internal static string PrepareDirectory(string path)
    {
        var directory = Directory.CreateDirectory(path, PrivateDirectory);
        if (!PrivateDocumentVolume.IsPrivateRoot(directory.FullName))
            throw new IOException("A family files directory is unavailable.");
        return directory.FullName;
    }

    private static string DirectoryName(string name)
    {
        var decomposed = name.Normalize(NormalizationForm.FormD);
        var withoutMarks = new string(decomposed.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) !=
            UnicodeCategory.NonSpacingMark).ToArray());
        var slug = NonAsciiNameCharacter().Replace(withoutMarks.ToLowerInvariant(), "-").Trim('-');
        return slug.Length == 0 ? "member" : slug[..Math.Min(slug.Length, 64)].TrimEnd('-');
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAsciiNameCharacter();
}
