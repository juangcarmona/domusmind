using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace DomusMind.ArchitectureTests;

/// <summary>The Knowledge and Removals modules (ADR-0021, ADR-0023, ADR-0027): own assemblies, own schemas, composed by the Api.</summary>
public sealed class KnowledgeAndRemovalsModuleTests
{
    public static TheoryData<string, string, string> Modules => new()
    {
        { "DomusMind.Modules.Knowledge", "knowledge", "KnowledgeDbContext.cs" },
        { "DomusMind.Modules.Removals", "removals", "RemovalsDbContext.cs" },
    };

    private static string Dir(string module) => Path.Combine(RepositoryPaths.Backend, module);

    private static string[] Sources(string module) => RepositoryPaths.SourceFiles(Dir(module)).ToArray();

    private static string[] References(string csproj) =>
        XDocument.Load(csproj).Descendants()
            .Where(e => e.Name.LocalName == "ProjectReference")
            .Select(e => Path.GetFileNameWithoutExtension(((string?)e.Attribute("Include") ?? string.Empty).Replace('\\', '/')))
            .ToArray();

    [Theory]
    [MemberData(nameof(Modules))]
    public void The_scans_see_the_module_and_its_contracts(string module, string schema, string dbContext)
    {
        Directory.Exists(Dir(module)).Should().BeTrue($"{module} must exist");
        Directory.Exists(Dir(module + ".Contracts")).Should().BeTrue($"{module}.Contracts must exist");
        Sources(module).Length.Should().BeGreaterThan(5, "a scan over zero files would pass vacuously");
        Sources(module).Should().Contain(f => f.EndsWith(dbContext, StringComparison.Ordinal));
        Sources(module + ".Contracts").Should().NotBeEmpty();
        schema.Should().NotBeEmpty();
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void The_module_and_its_contracts_are_in_the_solution_and_the_Api_references_the_module(string module, string schema, string dbContext)
    {
        var solution = File.ReadAllText(Path.Combine(RepositoryPaths.Root, "DomusMind.slnx"));
        solution.Should().Contain($"{module}/{module}.csproj").And.Contain($"{module}.Contracts/{module}.Contracts.csproj");
        References(Path.Combine(RepositoryPaths.Backend, "DomusMind.Api", "DomusMind.Api.csproj")).Should().Contain(module);
        (schema + dbContext).Should().NotBeEmpty();
    }

    [Fact]
    public void The_Api_composes_both_modules_and_migrates_the_ledger_before_Knowledge_after_the_core()
    {
        var program = File.ReadAllText(Path.Combine(RepositoryPaths.Backend, "DomusMind.Api", "Program.cs"));
        program.Should().Contain("AddRemovalsModule(builder.Configuration)").And.Contain("AddKnowledgeModule(builder.Configuration)");

        var core = program.IndexOf("dbContext.Database.MigrateAsync()", StringComparison.Ordinal);
        var removals = program.IndexOf("RemovalsModule.MigrateRemovalsAsync", StringComparison.Ordinal);
        var knowledge = program.IndexOf("KnowledgeModule.MigrateKnowledgeAsync", StringComparison.Ordinal);
        core.Should().BeGreaterThan(0);
        removals.Should().BeGreaterThan(core);
        knowledge.Should().BeGreaterThan(removals, "Knowledge reconciles against the ledger, so the ledger is migrated first");
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void The_DbContext_maps_its_own_schema_and_keeps_the_history_table_in_it(string module, string schema, string dbContext)
    {
        var schemas = Sources(module).SelectMany(f => ModuleObligationTests.MappedSchemas(File.ReadAllText(f))).Distinct().ToArray();
        schemas.Should().Equal(schema);

        var persistence = Sources(module).Single(f => f.EndsWith(dbContext.Replace("DbContext", "Persistence"), StringComparison.Ordinal));
        File.ReadAllText(persistence).Should().Contain("MigrationsHistoryTable(\"__EFMigrationsHistory\"");
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void The_module_references_no_other_module_implementation_and_no_core_assembly(string module, string schema, string dbContext)
    {
        var references = References(Path.Combine(Dir(module), module + ".csproj"));

        references.Where(r => r.StartsWith("DomusMind.Modules.", StringComparison.Ordinal) && !r.EndsWith(".Contracts", StringComparison.Ordinal))
            .Should().BeEmpty("a module reaches another module only through its Contracts (DMARCH002)");
        references.Should().NotContain(["DomusMind.Infrastructure", "DomusMind.Domain", "DomusMind.Contracts"]);
        (schema + dbContext).Should().NotBeEmpty();
    }

    [Fact]
    public void Removals_depends_on_no_other_module_so_every_module_can_use_the_ledger()
    {
        var references = References(Path.Combine(Dir("DomusMind.Modules.Removals"), "DomusMind.Modules.Removals.csproj"));
        references.Where(r => r.StartsWith("DomusMind.Modules.", StringComparison.Ordinal)).Should().OnlyContain(r => r == "DomusMind.Modules.Removals.Contracts");

        var knowledge = References(Path.Combine(Dir("DomusMind.Modules.Knowledge"), "DomusMind.Modules.Knowledge.csproj"));
        knowledge.Should().Contain("DomusMind.Modules.Removals.Contracts", "reconciliation reads the ledger through its contract");
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void The_module_has_no_controller_and_names_no_core_namespace(string module, string schema, string dbContext)
    {
        var forbidden = new[] { "ControllerBase", "[ApiController]", "DomusMind.Infrastructure", "DomusMind.Domain", "DomusMind.Application.Features", "IDomusMindDbContext" };

        var offenders = Sources(module)
            .Where(f => !f.Contains("/Migrations/", StringComparison.Ordinal))
            .Where(f => forbidden.Any(t => File.ReadAllText(f).Contains(t, StringComparison.Ordinal)))
            .ToArray();

        offenders.Should().BeEmpty();
        (schema + dbContext).Should().NotBeEmpty();
    }

    [Theory]
    [InlineData("DomusMind.Modules.Knowledge", "KnowledgeModule")]
    [InlineData("DomusMind.Modules.Removals", "RemovalsModule")]
    public void The_only_public_entry_point_is_the_module_class(string module, string entryPoint)
    {
        var publicTypes = Sources(module)
            .Where(f => !f.Contains("/Migrations/", StringComparison.Ordinal))
            .SelectMany(f => File.ReadAllLines(f).Where(l => Regex.IsMatch(l, @"^public\s+(static\s+|sealed\s+|abstract\s+)*(class|record|struct|enum|interface)\b")))
            .ToArray();

        publicTypes.Should().ContainSingle().Which.Should().Contain("class " + entryPoint);
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void The_module_has_migrations_and_each_has_a_Down(string module, string schema, string dbContext)
    {
        var migrations = Directory.GetFiles(Path.Combine(Dir(module), "Infrastructure", "Migrations"), "*.cs")
            .Where(f => !f.EndsWith(".Designer.cs", StringComparison.Ordinal) && !f.EndsWith("ModelSnapshot.cs", StringComparison.Ordinal))
            .ToArray();

        migrations.Should().NotBeEmpty();
        migrations.Should().OnlyContain(f => File.ReadAllText(f).Contains("protected override void Down", StringComparison.Ordinal));
        (schema + dbContext).Should().NotBeEmpty();
    }

    [Fact]
    public void The_Knowledge_Domain_folder_exists_and_is_framework_free()
    {
        var domain = Directory.GetFiles(Path.Combine(Dir("DomusMind.Modules.Knowledge"), "Domain"), "*.cs");
        domain.Should().NotBeEmpty();
        domain.Where(f => ModuleObligationTests.ReferencesForbiddenNamespace(File.ReadAllText(f))).Should().BeEmpty();
    }

    [Fact]
    public void The_ledger_contract_exposes_the_three_operations_and_no_content_type()
    {
        var contract = Sources("DomusMind.Modules.Removals.Contracts").Select(File.ReadAllText).Aggregate((a, b) => a + "\n" + b);

        contract.Should().Contain("interface IRemovalLedger")
            .And.Contain("RecordAsync").And.Contain("ReadSinceAsync").And.Contain("ReadAllAsync");
        contract.Should().NotContain("Content").And.NotContain("Body").And.NotContain("Text");
    }
}
