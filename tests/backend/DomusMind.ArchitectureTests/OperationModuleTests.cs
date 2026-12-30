using System.Xml.Linq;

namespace DomusMind.ArchitectureTests;

/// <summary>The Operation module (ADR-0019, ADR-0023, ADR-0026): own assembly, own schema "operation", one-file use cases.</summary>
public sealed class OperationModuleTests
{
    private const string Module = "DomusMind.Modules.Operation";
    private static string ModuleDir => Path.Combine(RepositoryPaths.Backend, Module);

    private static string[] References(string csproj) =>
        XDocument.Load(csproj).Descendants()
            .Where(e => e.Name.LocalName == "ProjectReference")
            .Select(e => Path.GetFileNameWithoutExtension(((string?)e.Attribute("Include") ?? string.Empty).Replace('\\', '/')))
            .ToArray();

    private static string[] UseCaseFiles() =>
        RepositoryPaths.SourceFiles(ModuleDir)
            .Where(f => System.Text.RegularExpressions.Regex.IsMatch(File.ReadAllText(f), @"class\s+Handler\b"))
            .ToArray();

    [Fact]
    public void The_module_assembly_exists_and_is_in_the_solution()
    {
        File.Exists(Path.Combine(ModuleDir, Module + ".csproj")).Should().BeTrue();
        File.ReadAllText(Path.Combine(RepositoryPaths.Root, "DomusMind.slnx")).Should().Contain(Module + "/" + Module + ".csproj");
    }

    [Fact]
    public void The_module_is_a_module_assembly_the_analyzers_govern()
    {
        // DMARCH001 to DMARCH006 attach to every assembly named DomusMind.Modules.* from the shared Directory.Build.props, so the
        // module cannot compile with a violation. This test proves the module is in their scope and holds targets for them.
        Module.Should().StartWith("DomusMind.Modules.");
        UseCaseFiles().Should().NotBeEmpty("the one-handler-per-file rule needs use cases to scan");
        var rules = File.ReadAllText(Path.Combine(RepositoryPaths.Backend, "DomusMind.ArchitectureAnalyzers", "ArchitectureRules.cs"));
        foreach (var id in new[] { "DMARCH001", "DMARCH002", "DMARCH003", "DMARCH004", "DMARCH005", "DMARCH006" })
        {
            rules.Should().Contain(id);
        }
    }

    [Fact]
    public void Each_use_case_file_declares_one_handler()
    {
        var offenders = UseCaseFiles()
            .Where(f => System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(f), @"class\s+Handler\b").Count != 1)
            .Select(Path.GetFileName)
            .ToArray();

        offenders.Should().BeEmpty();
        UseCaseFiles().Select(Path.GetFileNameWithoutExtension).Should().Contain(
            ["RegisterNode", "CreateEnrolmentToken", "DisableNode", "GrantCapability", "RevokeCapability", "RequestReading",
             "ListNodes", "Enrol", "ClaimRequests", "ReportResult"]);
    }

    [Fact]
    public void The_DbContext_maps_only_the_operation_schema_and_the_module_has_a_migration()
    {
        var sources = RepositoryPaths.SourceFiles(ModuleDir).ToArray();

        sources.Any(f => File.ReadAllText(f).Contains("HasDefaultSchema(Schema)", StringComparison.Ordinal)
                      || File.ReadAllText(f).Contains("HasDefaultSchema(\"operation\")", StringComparison.Ordinal)).Should().BeTrue();
        File.ReadAllText(Path.Combine(ModuleDir, "Persistence", "OperationDbContext.cs")).Should().Contain("\"operation\"");
        Directory.Exists(Path.Combine(ModuleDir, "Persistence", "Migrations")).Should().BeTrue();
        Directory.GetFiles(Path.Combine(ModuleDir, "Persistence", "Migrations"), "*.cs").Should().NotBeEmpty();
    }

    [Fact]
    public void The_module_has_no_controller()
    {
        var files = RepositoryPaths.SourceFiles(ModuleDir).ToArray();
        files.Should().NotBeEmpty();

        files.Where(f => File.ReadAllText(f).Contains("ControllerBase", StringComparison.Ordinal)
                      || File.ReadAllText(f).Contains("[ApiController]", StringComparison.Ordinal))
            .Should().BeEmpty("modules expose endpoints, not controllers (DMARCH005)");
    }

    [Fact]
    public void The_module_references_no_other_module_implementation_and_no_Infrastructure()
    {
        var references = References(Path.Combine(ModuleDir, Module + ".csproj"));

        references.Should().NotBeEmpty();
        references.Should().Contain("DomusMind.Node.Protocol");
        references.Where(r => r.StartsWith("DomusMind.Modules.", StringComparison.Ordinal) && !r.EndsWith(".Contracts", StringComparison.Ordinal))
            .Should().BeEmpty("a module reaches another module only through its Contracts (DMARCH002)");
        references.Should().NotContain("DomusMind.Infrastructure").And.NotContain("DomusMind.Domain").And.NotContain("DomusMind.Contracts");
    }

    [Fact]
    public void The_module_uses_only_shared_event_ports_and_its_own_domain()
    {
        var files = RepositoryPaths.SourceFiles(ModuleDir).Where(f => !f.Contains("/Migrations/", StringComparison.Ordinal)).ToArray();
        files.Should().NotBeEmpty();
        var offenders = files
            .SelectMany(f => File.ReadAllLines(f).Where(HasForbiddenCoreReference).Select(line => Path.GetFileName(f) + ": " + line.Trim()))
            .ToArray();

        offenders.Should().BeEmpty("a module does not read core tables or core features (ADR-0023 decision 3)");
    }

    [Theory]
    [InlineData("using DomusMind.Domain.Operation;", false)]
    [InlineData("using DomusMind.Domain.Abstractions;", false)]
    [InlineData("using Events = DomusMind.Application.Abstractions.Persistence.IEventLogWriter;", false)]
    [InlineData("using DomusMind.Domain.Family;", true)]
    [InlineData("using DomusMind.Domain.OperationElsewhere;", true)]
    [InlineData("using DomusMind.Application.Abstractions.Persistence;", true)]
    [InlineData("IDomusMindDbContext core", true)]
    [InlineData("using DomusMind.Infrastructure.Persistence;", true)]
    public void Core_reference_scan_distinguishes_shared_event_contracts_from_core_data_access(string source, bool forbidden) =>
        HasForbiddenCoreReference(source).Should().Be(forbidden);

    private static bool HasForbiddenCoreReference(string source)
    {
        // The module owns this domain namespace, as migrated modules do; event-log ports are shared contracts.
        source = System.Text.RegularExpressions.Regex.Replace(source, @"\bDomusMind\.Domain\.(?:Operation|Abstractions)\b", "OwnedOrSharedDomain");
        source = System.Text.RegularExpressions.Regex.Replace(source,
            @"\bDomusMind\.Application\.Abstractions\.Persistence\.(?:IEventLogWriter|IEventLogCommitParticipant)\b", "SharedEventPort");
        return new[] { "DomusMind.Application.Features", "DomusMind.Application.Abstractions.Persistence", "IDomusMindDbContext",
            "DomusMind.Domain", "DomusMind.Contracts", "DomusMind.Infrastructure" }.Any(t => source.Contains(t, StringComparison.Ordinal));
    }

    [Fact]
    public void The_module_domain_folder_is_framework_free_and_not_empty()
    {
        var files = RepositoryPaths.SourceFiles(Path.Combine(ModuleDir, "Domain")).ToArray();

        files.Should().NotBeEmpty();
        files.Where(f => ModuleObligationTests.ReferencesForbiddenNamespace(File.ReadAllText(f))).Should().BeEmpty();
    }

    [Fact]
    public void The_module_baseline_of_unmoved_modules_is_unaffected()
    {
        File.ReadAllLines(Path.Combine(RepositoryPaths.ArchitectureData, "modules-not-yet-moved.txt"))
            .Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith('#'))
            .Should().NotContain("Operation", "Operation is a new module, not a moved feature folder");
        Directory.Exists(Path.Combine(RepositoryPaths.Backend, "DomusMind.Application", "Features", "Operation")).Should().BeFalse();
    }

    [Fact]
    public void The_module_is_called_once_from_Program()
    {
        var program = File.ReadAllText(Path.Combine(RepositoryPaths.Backend, "DomusMind.Api", "Program.cs"));

        program.Should().Contain("AddOperationModule").And.Contain("MapOperationEndpoints").And.Contain("MigrateOperationAsync");
    }
}
