using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Recipes;

/// <summary>The manifest that the administrator of the machine installs with a recipe. The notes say what is new in this version.</summary>
public sealed record RecipeManifest(string Name, string Version, string Title, int MaximumChanges, string? Notes = null);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow)]
[JsonSerializable(typeof(RecipeManifest))]
internal sealed partial class RecipeManifestJson : JsonSerializerContext
{
}

/// <summary>
/// A recipe on this machine: a folder with <c>manifest.json</c>, the program <c>run</c> and the files it needs. The digest
/// covers the name and content of every file, so any change is a different recipe (ADR-0033). A folder with a link or
/// another folder is not a recipe.
/// </summary>
public sealed record InstalledRecipe(string Folder, RecipeManifest Manifest, string Digest)
{
    private const string ManifestFile = "manifest.json";
    private const string Program = "run";
    private const long MaximumBytes = 4 * 1024 * 1024;
    private const int MaximumFiles = 50;

    public static InstalledRecipe? Load(string directory, string folderName)
    {
        if (!RecipeProtocol.IsValidName(folderName)) return null;
        try
        {
            var folder = new DirectoryInfo(Path.Combine(directory, folderName));
            if (!folder.Exists || folder.LinkTarget is not null) return null;
            var entries = folder.GetFileSystemInfos().OrderBy(entry => entry.Name, StringComparer.Ordinal).ToArray();
            if (entries.Length > MaximumFiles || entries.Any(entry => entry is not FileInfo || entry.LinkTarget is not null)
                || entries.Cast<FileInfo>().Sum(file => file.Length) > MaximumBytes
                || !entries.Any(entry => entry.Name == Program)) return null;
            var listing = new StringBuilder();
            foreach (var entry in entries)
                listing.Append(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(entry.FullName)))).Append("  ").Append(entry.Name).Append('\n');
            var manifest = JsonSerializer.Deserialize(File.ReadAllBytes(Path.Combine(folder.FullName, ManifestFile)), RecipeManifestJson.Default.RecipeManifest);
            return manifest is not null && RecipeProtocol.IsValidName(manifest.Name) && manifest.MaximumChanges > 0
                && !string.IsNullOrWhiteSpace(manifest.Version) && !string.IsNullOrWhiteSpace(manifest.Title)
                ? new(folderName, manifest, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(listing.ToString())))) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    public static IEnumerable<string> Names(string directory)
    {
        try
        {
            return new DirectoryInfo(directory).GetDirectories().Select(folder => folder.Name)
                .Order(StringComparer.Ordinal).Take(RecipeProtocol.MaximumRecipes).ToArray();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
