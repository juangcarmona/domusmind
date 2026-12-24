using System.Text.RegularExpressions;

namespace DomusMind.ArchitectureTests;

/// <summary>Obligations on module assemblies. Vacuous while no DomusMind.Modules.* project exists.</summary>
public sealed class ModuleObligationTests
{
    private static string[] ModuleDirectories() =>
        Directory.GetDirectories(RepositoryPaths.Backend, "DomusMind.Modules.*")
            .Where(d => !d.EndsWith(".Contracts", StringComparison.Ordinal) && !d.EndsWith(".Tests", StringComparison.Ordinal))
            .ToArray();

    [Fact]
    public void Module_domain_folders_reference_no_framework_namespace()
    {
        var forbidden = new Regex(@"^\s*using\s+(Microsoft\.EntityFrameworkCore|Microsoft\.AspNetCore|Npgsql|System\.Data|DomusMind\.Infrastructure)", RegexOptions.Multiline);
        var offenders = ModuleDirectories()
            .Select(m => Path.Combine(m, "Domain"))
            .Where(Directory.Exists)
            .SelectMany(RepositoryPaths.SourceFiles)
            .Where(f => forbidden.IsMatch(File.ReadAllText(f)))
            .ToArray();

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void Module_DbContext_maps_only_its_own_schema()
    {
        var schema = new Regex(@"HasDefaultSchema\(\s*""([^""]+)""\s*\)");
        foreach (var module in ModuleDirectories())
        {
            var name = Path.GetFileName(module)["DomusMind.Modules.".Length..].ToLowerInvariant();
            var schemas = RepositoryPaths.SourceFiles(module)
                .SelectMany(f => schema.Matches(File.ReadAllText(f)).Select(m => m.Groups[1].Value.ToLowerInvariant()))
                .Distinct()
                .ToArray();

            schemas.Should().BeEquivalentTo([name], $"module {name} maps its own schema only (ADR-0023)");
        }
    }
}
