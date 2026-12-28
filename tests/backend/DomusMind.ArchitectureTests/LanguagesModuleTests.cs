using System.Xml.Linq;

namespace DomusMind.ArchitectureTests;

/// <summary>The first moved module (ADR-0023, ADR-0026): DomusMind.Modules.Languages and its Contracts assembly.</summary>
public sealed class LanguagesModuleTests
{
    private const string Module = "DomusMind.Modules.Languages";
    private static string ModuleDir => Path.Combine(RepositoryPaths.Backend, Module);
    private static string ContractsDir => Path.Combine(RepositoryPaths.Backend, Module + ".Contracts");

    private static string ProjectName(string include) => Path.GetFileNameWithoutExtension(include.Replace('\\', '/'));

    private static string[] References(string csproj) =>
        XDocument.Load(csproj).Descendants()
            .Where(e => e.Name.LocalName == "ProjectReference")
            .Select(e => ProjectName((string?)e.Attribute("Include") ?? string.Empty))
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
        var offenders = RepositoryPaths.SourceFiles(ModuleDir)
            .Where(f => File.ReadAllText(f).Contains("ControllerBase", StringComparison.Ordinal)
                     || File.ReadAllText(f).Contains("[ApiController]", StringComparison.Ordinal))
            .ToArray();

        offenders.Should().BeEmpty("modules expose endpoints, not controllers (DMARCH005)");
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
    public void The_module_uses_only_the_messaging_abstractions_of_the_core()
    {
        // The module project references all of DomusMind.Application only to reach the messaging interfaces
        // (section 11 records the gap). Until a messaging-abstractions assembly exists, this test keeps the
        // module off core persistence, features, domain and shared contracts (ADR-0023 decision 3).
        var forbidden = new[]
        {
            "DomusMind.Application.Features", "DomusMind.Application.Abstractions.Persistence", "IDomusMindDbContext",
            "DomusMind.Domain", "DomusMind.Contracts", "DomusMind.Infrastructure"
        };

        var offenders = RepositoryPaths.SourceFiles(ModuleDir)
            .Where(f => !f.Contains("/Migrations/", StringComparison.Ordinal) && !f.Contains("\\Migrations\\", StringComparison.Ordinal))
            .SelectMany(f => File.ReadAllLines(f)
                .Where(line => forbidden.Any(t => line.Contains(t, StringComparison.Ordinal)))
                .Select(line => Path.GetFileName(f) + ": " + line.Trim()))
            .ToArray();

        offenders.Should().BeEmpty("a module does not read core tables or core features (ADR-0023 decision 3)");
    }

    [Fact]
    public void Application_and_Family_depend_on_the_Contracts_assembly_only()
    {
        var application = References(Path.Combine(RepositoryPaths.Backend, "DomusMind.Application", "DomusMind.Application.csproj"));

        application.Should().Contain(Module + ".Contracts");
        application.Should().NotContain(Module);
    }

    [Fact]
    public void The_Contracts_assembly_holds_the_port_and_the_response_models()
    {
        var files = RepositoryPaths.SourceFiles(ContractsDir).Select(Path.GetFileName).ToArray();

        files.Should().Contain(["ISupportedLanguageReader.cs", "SupportedLanguageItem.cs", "SupportedLanguagesResponse.cs"]);
    }

    [Fact]
    public void The_duplicates_are_gone_from_Application_and_the_shared_Contracts()
    {
        Directory.Exists(Path.Combine(RepositoryPaths.Backend, "DomusMind.Application", "Features", "Languages")).Should().BeFalse();
        Directory.Exists(Path.Combine(RepositoryPaths.Backend, "DomusMind.Application", "Abstractions", "Languages")).Should().BeFalse();
        Directory.Exists(Path.Combine(RepositoryPaths.Backend, "DomusMind.Contracts", "Languages")).Should().BeFalse();
    }
}
