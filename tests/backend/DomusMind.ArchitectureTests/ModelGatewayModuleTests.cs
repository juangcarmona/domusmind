using System.Xml.Linq;

namespace DomusMind.ArchitectureTests;

/// <summary>The Model gateway module (ADR-0028, ADR-0023): the core's model endpoint in the schema "models", and the development stub.</summary>
public sealed class ModelGatewayModuleTests
{
    private const string Module = "DomusMind.Modules.ModelGateway";
    private static string ModuleDir => Path.Combine(RepositoryPaths.Backend, Module);

    private static string[] References(string csproj) =>
        XDocument.Load(csproj).Descendants()
            .Where(e => e.Name.LocalName == "ProjectReference")
            .Select(e => Path.GetFileNameWithoutExtension(((string?)e.Attribute("Include") ?? string.Empty).Replace('\\', '/')))
            .ToArray();

    private static string[] ModuleSources() => RepositoryPaths.SourceFiles(ModuleDir).ToArray();

    [Fact]
    public void The_scans_see_the_module_sources_and_the_three_modules()
    {
        ModuleSources().Length.Should().BeGreaterThan(6, "a scan over zero files would pass vacuously");
        ModuleSources().Should().Contain(f => f.EndsWith("ModelGatewayDbContext.cs", StringComparison.Ordinal));
        Directory.GetDirectories(RepositoryPaths.Backend, "DomusMind.Modules.*")
            .Select(Path.GetFileName).Should().Contain(["DomusMind.Modules.Languages", "DomusMind.Modules.Platform", Module]);
    }

    [Fact]
    public void The_module_is_in_the_solution_and_the_Api_composes_it_after_the_Platform_migration()
    {
        var solution = File.ReadAllText(Path.Combine(RepositoryPaths.Root, "DomusMind.slnx"));
        solution.Should().Contain(Module + "/" + Module + ".csproj");
        solution.Should().Contain("DomusMind.Modules.Platform.Contracts/DomusMind.Modules.Platform.Contracts.csproj");
        solution.Should().Contain("DomusMind.Dev.ModelStub/DomusMind.Dev.ModelStub.csproj");
        References(Path.Combine(RepositoryPaths.Backend, "DomusMind.Api", "DomusMind.Api.csproj")).Should().Contain(Module);

        var program = File.ReadAllText(Path.Combine(RepositoryPaths.Backend, "DomusMind.Api", "Program.cs"));
        program.Should().Contain("AddModelGatewayModule(builder.Configuration)").And.Contain("MapModelGatewayEndpoints()");
        var platform = program.IndexOf("PlatformModule.MigratePlatformAsync", StringComparison.Ordinal);
        var gateway = program.IndexOf("ModelGatewayModule.MigrateModelGatewayAsync", StringComparison.Ordinal);
        platform.Should().BeGreaterThan(0);
        gateway.Should().BeGreaterThan(platform, "migrations run core, Languages, Platform, Model gateway");
    }

    [Fact]
    public void The_DbContext_maps_the_models_schema_and_nothing_else()
    {
        var schemas = ModuleSources().SelectMany(f => ModuleObligationTests.MappedSchemas(File.ReadAllText(f))).Distinct().ToArray();

        schemas.Should().Equal("models");
        File.ReadAllText(Path.Combine(ModuleDir, "Persistence", "ModelGatewayDbContext.cs")).Should().Contain("Schema = \"models\"");
        File.ReadAllText(Path.Combine(ModuleDir, "Persistence", "ModelGatewayPersistence.cs")).Should().Contain("MigrationsHistoryTable(\"__EFMigrationsHistory\", ModelGatewayDbContext.Schema)");
    }

    [Fact]
    public void The_module_reaches_the_Platform_only_through_its_Contracts()
    {
        var references = References(Path.Combine(ModuleDir, Module + ".csproj"));

        references.Should().Contain("DomusMind.Modules.Platform.Contracts");
        references.Where(r => r.StartsWith("DomusMind.Modules.", StringComparison.Ordinal) && !r.EndsWith(".Contracts", StringComparison.Ordinal))
            .Should().BeEmpty("a module reaches another module only through its Contracts (DMARCH002)");
        references.Should().NotContain(["DomusMind.Infrastructure", "DomusMind.Domain", "DomusMind.Contracts"]);
    }

    [Fact]
    public void The_Platform_Contracts_assembly_references_nothing()
    {
        var csproj = XDocument.Load(Path.Combine(RepositoryPaths.Backend, "DomusMind.Modules.Platform.Contracts", "DomusMind.Modules.Platform.Contracts.csproj"));

        csproj.Descendants().Where(e => e.Name.LocalName is "ProjectReference" or "PackageReference" or "FrameworkReference")
            .Should().BeEmpty("contracts carry shared shapes only");
    }

    [Fact]
    public void The_module_has_no_controller_and_names_no_core_namespace()
    {
        var forbidden = new[] { "ControllerBase", "[ApiController]", "DomusMind.Infrastructure", "DomusMind.Domain", "DomusMind.Application.Features", "IDomusMindDbContext", "DomusMind.Modules.Platform;" };

        var offenders = ModuleSources()
            .Where(f => !f.Contains("/Migrations/", StringComparison.Ordinal))
            .Where(f => forbidden.Any(t => File.ReadAllText(f).Contains(t, StringComparison.Ordinal)))
            .ToArray();

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void The_only_public_entry_point_is_ModelGatewayModule()
    {
        var publicTypes = ModuleSources()
            .Where(f => !f.Contains("/Migrations/", StringComparison.Ordinal))
            .SelectMany(f => File.ReadAllLines(f).Where(l => System.Text.RegularExpressions.Regex.IsMatch(l, @"^public\s+(static\s+|sealed\s+|abstract\s+)*(class|record|struct|enum|interface)\b")))
            .ToArray();

        publicTypes.Should().ContainSingle().Which.Should().Contain("class ModelGatewayModule");
    }

    [Fact]
    public void The_module_has_a_migration_with_a_Down()
    {
        var directory = Path.Combine(ModuleDir, "Persistence", "Migrations");
        Directory.Exists(directory).Should().BeTrue();
        var migrations = Directory.GetFiles(directory, "*.cs")
            .Where(f => !f.EndsWith(".Designer.cs", StringComparison.Ordinal) && !f.EndsWith("ModelSnapshot.cs", StringComparison.Ordinal))
            .ToArray();

        migrations.Should().NotBeEmpty();
        migrations.Should().OnlyContain(f => File.ReadAllText(f).Contains("protected override void Down", StringComparison.Ordinal));
    }

    [Fact]
    public void The_stub_is_standalone_and_has_no_secret_in_its_sources()
    {
        var stubDir = Path.Combine(RepositoryPaths.Backend, "DomusMind.Dev.ModelStub");
        var sources = RepositoryPaths.SourceFiles(stubDir).ToArray();

        sources.Length.Should().BeGreaterThan(1, "a scan over zero files would pass vacuously");
        References(Path.Combine(stubDir, "DomusMind.Dev.ModelStub.csproj")).Should().BeEmpty("the stub knows no household or core type");
        sources.Should().OnlyContain(f => !File.ReadAllText(f).Contains("DomusMind.Modules", StringComparison.Ordinal));
    }
}
