using System.Xml.Linq;

namespace DomusMind.ArchitectureTests;

/// <summary>The Platform module (ADR-0018, ADR-0023): queue, leases and notifications in the schema "platform".</summary>
public sealed class PlatformModuleTests
{
    private const string Module = "DomusMind.Modules.Platform";
    private static string ModuleDir => Path.Combine(RepositoryPaths.Backend, Module);

    private static string[] References(string csproj) =>
        XDocument.Load(csproj).Descendants()
            .Where(e => e.Name.LocalName == "ProjectReference")
            .Select(e => Path.GetFileNameWithoutExtension(((string?)e.Attribute("Include") ?? string.Empty).Replace('\\', '/')))
            .ToArray();

    private static string[] ModuleSources() => RepositoryPaths.SourceFiles(ModuleDir).ToArray();

    [Fact]
    public void The_scans_see_the_module_sources_and_both_modules()
    {
        ModuleSources().Length.Should().BeGreaterThan(10, "a scan over zero files would pass vacuously");
        ModuleSources().Should().Contain(f => f.EndsWith("PlatformDbContext.cs", StringComparison.Ordinal));
        Directory.GetDirectories(RepositoryPaths.Backend, "DomusMind.Modules.*")
            .Select(Path.GetFileName).Should().Contain(["DomusMind.Modules.Languages", Module]);
    }

    [Fact]
    public void The_module_is_in_the_solution_and_the_Api_composes_it_after_the_Languages_migration()
    {
        File.ReadAllText(Path.Combine(RepositoryPaths.Root, "DomusMind.slnx")).Should().Contain(Module + "/" + Module + ".csproj");
        References(Path.Combine(RepositoryPaths.Backend, "DomusMind.Api", "DomusMind.Api.csproj")).Should().Contain(Module);

        var program = File.ReadAllText(Path.Combine(RepositoryPaths.Backend, "DomusMind.Api", "Program.cs"));
        program.Should().Contain("AddPlatformModule(builder.Configuration)");
        var core = program.IndexOf("dbContext.Database.MigrateAsync()", StringComparison.Ordinal);
        var languages = program.IndexOf("LanguagesModule.MigrateLanguagesAsync", StringComparison.Ordinal);
        var platform = program.IndexOf("PlatformModule.MigratePlatformAsync", StringComparison.Ordinal);
        core.Should().BeGreaterThan(0);
        languages.Should().BeGreaterThan(core);
        platform.Should().BeGreaterThan(languages, "migrations run core, Languages, Platform");
    }

    [Fact]
    public void The_DbContext_maps_the_platform_schema_and_nothing_else()
    {
        var schemas = ModuleSources().SelectMany(f => ModuleObligationTests.MappedSchemas(File.ReadAllText(f))).Distinct().ToArray();

        schemas.Should().Equal("platform");
        File.ReadAllText(Path.Combine(ModuleDir, "Persistence", "PlatformDbContext.cs")).Should().Contain("Schema = \"platform\"");
        File.ReadAllText(Path.Combine(ModuleDir, "Persistence", "PlatformPersistence.cs")).Should().Contain("MigrationsHistoryTable(\"__EFMigrationsHistory\", PlatformDbContext.Schema)");
    }

    [Fact]
    public void The_module_references_no_other_module_implementation_and_no_Infrastructure()
    {
        var references = References(Path.Combine(ModuleDir, Module + ".csproj"));

        references.Where(r => r.StartsWith("DomusMind.Modules.", StringComparison.Ordinal) && !r.EndsWith(".Contracts", StringComparison.Ordinal))
            .Should().BeEmpty("a module reaches another module only through its Contracts (DMARCH002)");
        references.Should().NotContain(["DomusMind.Infrastructure", "DomusMind.Domain", "DomusMind.Contracts"]);
    }

    [Fact]
    public void The_module_has_no_controller_and_names_no_core_namespace()
    {
        var offenders = ModuleSources()
            .Where(f => !f.Contains("/Migrations/", StringComparison.Ordinal))
            .Where(f => HasForbiddenCoreReference(File.ReadAllText(f)))
            .ToArray();

        offenders.Should().BeEmpty();
    }

    [Theory]
    [InlineData("using DomusMind.Domain.Abstractions;", false)]
    [InlineData("using DomusMind.Modules.Operation.Contracts;", false)]
    [InlineData("using Confirmed = DomusMind.Domain.Operation.Events.RepositoryPreparationConfirmed;", false)]
    [InlineData("using Confirmed = DomusMind.Domain.Operation.Events.RepositoryApplicationConfirmed;", false)]
    [InlineData("using Confirmed = DomusMind.Domain.Operation.Events.RepositoryApplicationConfirmedOther;", true)]
    [InlineData("using DomusMind.Domain.Operation;", true)]
    [InlineData("using DomusMind.Domain.Family;", true)]
    [InlineData("IDomusMindDbContext core", true)]
    [InlineData("using DomusMind.Infrastructure.Persistence;", true)]
    public void Core_reference_scan_allows_only_shared_domain_abstractions(string source, bool forbidden) =>
        HasForbiddenCoreReference(source).Should().Be(forbidden);

    private static bool HasForbiddenCoreReference(string source)
    {
        source = System.Text.RegularExpressions.Regex.Replace(source, @"\bDomusMind\.Domain\.Abstractions\b", "SharedDomainAbstractions");
        // The event is exported by Operation.Contracts; its legacy domain namespace is not its physical assembly.
        source = System.Text.RegularExpressions.Regex.Replace(source,
            @"\bDomusMind\.Domain\.Operation\.Events\.(RepositoryPreparationConfirmed|RepositoryApplicationConfirmed)\b", "OperationContractEvent");
        return new[] { "ControllerBase", "[ApiController]", "DomusMind.Infrastructure", "DomusMind.Domain", "DomusMind.Application.Features", "IDomusMindDbContext" }
            .Any(t => source.Contains(t, StringComparison.Ordinal));
    }

    [Fact]
    public void The_only_public_entry_point_is_PlatformModule()
    {
        var publicTypes = ModuleSources()
            .Where(f => !f.Contains("/Migrations/", StringComparison.Ordinal))
            .SelectMany(f => File.ReadAllLines(f).Where(l => System.Text.RegularExpressions.Regex.IsMatch(l, @"^public\s+(static\s+|sealed\s+|abstract\s+)*(class|record|struct|enum|interface)\b")))
            .ToArray();

        publicTypes.Should().ContainSingle().Which.Should().Contain("class PlatformModule");
    }

    [Fact]
    public void The_module_has_a_migration_with_a_Down()
    {
        var migrations = Directory.GetFiles(Path.Combine(ModuleDir, "Persistence", "Migrations"), "*.cs")
            .Where(f => !f.EndsWith(".Designer.cs", StringComparison.Ordinal) && !f.EndsWith("ModelSnapshot.cs", StringComparison.Ordinal))
            .ToArray();

        migrations.Should().NotBeEmpty();
        migrations.Should().OnlyContain(f => File.ReadAllText(f).Contains("protected override void Down", StringComparison.Ordinal));
    }

    [Fact]
    public void Every_route_under_api_agent_requires_an_AgentHost_policy_except_the_token_exchange()
    {
        // The anti-forgery boundary exempts /api/agent/* because the AgentHost scheme never accepts a cookie. That holds only while
        // every route there is bound to an AgentHost policy, so a cookie-authenticated route cannot be added without failing here.
        var sources = RepositoryPaths.SourceFiles(RepositoryPaths.Backend)
            .Where(f => !f.Contains("/Migrations/", StringComparison.Ordinal))
            .Select(File.ReadAllText)
            .ToArray();
        var literal = sources
            .SelectMany(t => System.Text.RegularExpressions.Regex.Matches(t, @"\.Map(?:Get|Post|Put|Patch|Delete)\(\s*""(?<route>/api/agent/[^""]*)""(?<statement>(?:(?!internal sealed |\.Map)[\s\S])*)"))
            .Select(m => (Route: m.Groups["route"].Value, Statement: m.Groups["statement"].Value));
        // Routes mapped through the agent route group: the work item group carries the work policy itself.
        var grouped = sources
            .SelectMany(t => System.Text.RegularExpressions.Regex.Matches(t, @"MapAgentRoutes\(\)(?<chain>\.MapWorkItemRoutes\(\))?\s*\.Map(?:Get|Post|Put|Patch|Delete)\(\s*""(?<route>/[^""]*)""(?<statement>(?:(?!internal sealed |\.Map)[\s\S])*)"))
            .Select(m => (Route: "/api/agent" + m.Groups["route"].Value,
                Statement: m.Groups["statement"].Value + (m.Groups["chain"].Success ? "RequireAuthorization(AgentHostAuth.WorkPolicy)" : string.Empty)));
        var routes = literal.Concat(grouped).ToArray();

        routes.Length.Should().BeGreaterThanOrEqualTo(5, "token, claim, heartbeat, complete and fail exist; a scan over none would pass vacuously");
        foreach (var (route, statement) in routes)
        {
            var bound = statement.Contains("RequireAuthorization(AgentHostAuth.", StringComparison.Ordinal);
            var tokenExchange = route == "/api/agent/token" && statement.Contains(".AllowAnonymous()", StringComparison.Ordinal);
            (bound || tokenExchange).Should().BeTrue($"{route} must require an AgentHost policy (or be the token exchange)");
        }
    }
}
