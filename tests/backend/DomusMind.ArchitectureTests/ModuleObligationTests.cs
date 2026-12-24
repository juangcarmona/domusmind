using System.Text.RegularExpressions;

namespace DomusMind.ArchitectureTests;

/// <summary>Obligations on module assemblies (DomusMind.Modules.*). Active since the Languages module moved (#474).</summary>
public sealed partial class ModuleObligationTests
{
    private static readonly string[] ForbiddenNamespaces =
        ["Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Npgsql", "System.Data", "DomusMind.Infrastructure"];

    [GeneratedRegex(@"(?:HasDefaultSchema\(\s*""([^""]+)""|ToTable\([^)]*schema\s*:\s*""([^""]+)""|\[Table\([^)]*Schema\s*=\s*""([^""]+)"")", RegexOptions.CultureInvariant)]
    private static partial Regex SchemaPattern();

    /// <summary>The schema a module owns. By default the module name; a module whose ADR names another schema is listed here.</summary>
    private static string SchemaOf(string moduleName) =>
        moduleName == "modelgateway" ? "models" : moduleName; // ADR-0028 names the schema "models".

    private static string[] ModuleDirectories() =>
        Directory.GetDirectories(RepositoryPaths.Backend, "DomusMind.Modules.*")
            .Where(d => !d.EndsWith(".Contracts", StringComparison.Ordinal) && !d.EndsWith(".Tests", StringComparison.Ordinal))
            .ToArray();

    /// <summary>True when the source names a forbidden namespace in any form: using, global using, alias or fully qualified.</summary>
    internal static bool ReferencesForbiddenNamespace(string source) =>
        ForbiddenNamespaces.Any(ns => Regex.IsMatch(source, @"(?<![\w.])" + Regex.Escape(ns) + @"(?![\w])", RegexOptions.CultureInvariant));

    /// <summary>Every schema name a source maps: default schema, ToTable schema argument or [Table] attribute.</summary>
    internal static string[] MappedSchemas(string source) =>
        SchemaPattern().Matches(source)
            .Select(m => m.Groups.Cast<Group>().Skip(1).First(g => g.Success).Value.ToLowerInvariant())
            .ToArray();

    [Fact]
    public void Module_domain_folders_reference_no_framework_namespace()
    {
        var offenders = ModuleDirectories()
            .Select(m => Path.Combine(m, "Domain"))
            .Where(Directory.Exists)
            .SelectMany(RepositoryPaths.SourceFiles)
            .Where(f => ReferencesForbiddenNamespace(File.ReadAllText(f)))
            .ToArray();

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void Module_DbContext_maps_only_its_own_schema()
    {
        foreach (var module in ModuleDirectories())
        {
            var name = Path.GetFileName(module)["DomusMind.Modules.".Length..].ToLowerInvariant();
            var schemas = RepositoryPaths.SourceFiles(module)
                .SelectMany(f => MappedSchemas(File.ReadAllText(f)))
                .Distinct()
                .ToArray();

            schemas.Should().BeSubsetOf([SchemaOf(name)], $"module {name} maps its own schema only (ADR-0023)");
        }
    }

    [Fact]
    public void Namespace_scan_recognises_every_reference_form()
    {
        ReferencesForbiddenNamespace("using Microsoft.EntityFrameworkCore;").Should().BeTrue();
        ReferencesForbiddenNamespace("global using Npgsql;").Should().BeTrue();
        ReferencesForbiddenNamespace("var x = new Microsoft.AspNetCore.Http.DefaultHttpContext();").Should().BeTrue();
        ReferencesForbiddenNamespace("using System.Collections.Generic;").Should().BeFalse();
    }

    [Fact]
    public void Schema_scan_recognises_every_mapping_form()
    {
        MappedSchemas("b.HasDefaultSchema(\"tasks\");").Should().Equal("tasks");
        MappedSchemas("b.ToTable(\"items\", schema: \"other\");").Should().Equal("other");
        MappedSchemas("[Table(\"items\", Schema = \"Other\")]").Should().Equal("other");
    }
}
