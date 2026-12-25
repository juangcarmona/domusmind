using System.Xml.Linq;

namespace DomusMind.ArchitectureTests;

/// <summary>DomusMind.Modules.Calendar and its Contracts assembly (ADR-0023, ADR-0024, ADR-0026).</summary>
public sealed class CalendarModuleTests
{
    private const string Module = "DomusMind.Modules.Calendar";
    private static string ModuleDir => Path.Combine(RepositoryPaths.Backend, Module);
    private static string ContractsDir => Path.Combine(RepositoryPaths.Backend, Module + ".Contracts");

    private static string[] References(string csproj) =>
        XDocument.Load(csproj).Descendants()
            .Where(e => e.Name.LocalName == "ProjectReference")
            .Select(e => Path.GetFileNameWithoutExtension(((string?)e.Attribute("Include") ?? string.Empty).Replace('\\', '/')))
            .ToArray();

    [Fact]
    public void The_module_and_its_Contracts_assembly_exist_and_are_in_the_solution()
    {
        File.Exists(Path.Combine(ModuleDir, Module + ".csproj")).Should().BeTrue();
        File.Exists(Path.Combine(ContractsDir, Module + ".Contracts.csproj")).Should().BeTrue();

        var solution = File.ReadAllText(Path.Combine(RepositoryPaths.Root, "DomusMind.slnx"));
        solution.Should().Contain(Module + "/" + Module + ".csproj");
        solution.Should().Contain(Module + ".Contracts/" + Module + ".Contracts.csproj");
    }

    [Fact]
    public void The_module_has_no_controller()
    {
        RepositoryPaths.SourceFiles(ModuleDir)
            .Where(f => File.ReadAllText(f).Contains("ControllerBase", StringComparison.Ordinal)
                     || File.ReadAllText(f).Contains("[ApiController]", StringComparison.Ordinal))
            .Should().BeEmpty("modules expose endpoints, not controllers (DMARCH005)");
    }

    [Fact]
    public void The_module_references_no_other_module_implementation_and_no_Infrastructure()
    {
        var references = References(Path.Combine(ModuleDir, Module + ".csproj"));

        references.Should().Contain(Module + ".Contracts");
        references.Where(r => r.StartsWith("DomusMind.Modules.", StringComparison.Ordinal) && !r.EndsWith(".Contracts", StringComparison.Ordinal))
            .Should().BeEmpty("a module reaches another module only through its Contracts (DMARCH002)");
        references.Should().NotContain("DomusMind.Infrastructure");
    }

    [Fact]
    public void The_Contracts_assembly_references_no_project()
    {
        References(Path.Combine(ContractsDir, Module + ".Contracts.csproj")).Should().BeEmpty();
    }

    [Fact]
    public void The_core_model_does_not_map_calendar_tables()
    {
        var configurations = Path.Combine(RepositoryPaths.Backend, "DomusMind.Infrastructure", "Persistence");
        RepositoryPaths.SourceFiles(configurations)
            .Where(file => !file.Contains("Migrations", StringComparison.Ordinal))
            .Select(File.ReadAllText)
            .Should().NotContain(source => source.Contains("ToTable(\"calendar_events\"", StringComparison.Ordinal)
                || source.Contains("ToTable(\"external_calendar_connections\"", StringComparison.Ordinal)
                || source.Contains("ToTable(\"calendar_timeline_notes\"", StringComparison.Ordinal));
    }

    [Fact]
    public void The_module_owns_its_schema_and_context()
    {
        File.ReadAllText(Path.Combine(ModuleDir, "Persistence", "CalendarDbContext.cs"))
            .Should().Contain("Schema = \"calendar\"");
        RepositoryPaths.SourceFiles(ModuleDir).Select(File.ReadAllText)
            .Should().NotContain(source => source.Contains("IDomusMindDbContext", StringComparison.Ordinal));
    }

    [Fact]
    public void Other_production_modules_do_not_use_the_Calendar_persistence()
    {
        var modules = Directory.GetDirectories(RepositoryPaths.Backend, "DomusMind.Modules.*")
            .Where(directory => directory != ModuleDir && !directory.EndsWith(".Contracts", StringComparison.Ordinal));
        foreach (var directory in modules)
            RepositoryPaths.SourceFiles(directory).Select(File.ReadAllText)
                .Should().NotContain(source => source.Contains("DomusMind.Modules.Calendar.Persistence", StringComparison.Ordinal));
    }
}
