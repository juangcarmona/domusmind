namespace DomusMind.ArchitectureTests;

public sealed class ResponsibilitiesModuleTests
{
    private static string Module => Path.Combine(RepositoryPaths.Backend, "DomusMind.Modules.Responsibilities");

    [Fact]
    public void The_core_model_does_not_map_the_area_table()
    {
        var coreConfigurations = Path.Combine(RepositoryPaths.Backend, "DomusMind.Infrastructure", "Persistence", "Configurations");
        RepositoryPaths.SourceFiles(coreConfigurations).Select(File.ReadAllText)
            .Should().NotContain(source => source.Contains("ToTable(\"responsibility_domains\"", StringComparison.Ordinal));
        File.ReadAllText(Path.Combine(RepositoryPaths.Backend, "DomusMind.Infrastructure", "Persistence", "DomusMindDbContext.cs"))
            .Should().NotContain("ResponsibilityDomain");
    }

    [Fact]
    public void The_module_owns_its_schema_and_reads_family_data_through_a_port()
    {
        File.ReadAllText(Path.Combine(Module, "Persistence", "ResponsibilitiesDbContext.cs"))
            .Should().Contain("Schema = \"responsibilities\"");
        RepositoryPaths.SourceFiles(Module).Select(File.ReadAllText)
            .Should().NotContain(source => source.Contains("IDomusMindDbContext", StringComparison.Ordinal)
                || source.Contains("Domain.Family.Family>", StringComparison.Ordinal)
                || source.Contains("DomusMind.Infrastructure", StringComparison.Ordinal));
        File.ReadAllText(Path.Combine(Module, "AreaAccess.cs")).Should().Contain("IHouseholdMemberReader");
    }

    [Fact]
    public void No_layer_project_keeps_Area_use_cases_or_reads_the_Area_aggregate()
    {
        Directory.Exists(Path.Combine(RepositoryPaths.Backend, "DomusMind.Application", "Features", "Responsibilities"))
            .Should().BeFalse();
        File.Exists(Path.Combine(RepositoryPaths.Backend, "DomusMind.Api", "Controllers", "ResponsibilityDomainsController.cs"))
            .Should().BeFalse();
        foreach (var project in new[] { "DomusMind.Application", "DomusMind.Infrastructure", "DomusMind.Mcp", "DomusMind.Api" })
            RepositoryPaths.SourceFiles(Path.Combine(RepositoryPaths.Backend, project)).Select(File.ReadAllText)
                .Should().NotContain(source => source.Contains("Set<ResponsibilityDomain>", StringComparison.Ordinal)
                    || source.Contains("Domain.Responsibilities.ResponsibilityDomain>", StringComparison.Ordinal),
                    $"{project} must reach Areas through the Contracts ports");
    }

    [Fact]
    public void Other_modules_use_Contracts_and_never_the_Responsibilities_persistence()
    {
        var modules = Directory.GetDirectories(RepositoryPaths.Backend, "DomusMind.Modules.*")
            .Where(directory => directory != Module && !directory.EndsWith(".Contracts", StringComparison.Ordinal));
        foreach (var directory in modules)
            RepositoryPaths.SourceFiles(directory).Select(File.ReadAllText)
                .Should().NotContain(source => source.Contains("DomusMind.Modules.Responsibilities.Persistence", StringComparison.Ordinal));
    }

    [Fact]
    public void The_Area_id_stays_a_strongly_typed_identifier_shared_through_the_domain_project()
    {
        var id = File.ReadAllText(Path.Combine(RepositoryPaths.Backend, "DomusMind.Domain", "Responsibilities", "ResponsibilityDomainId.cs"));
        id.Should().Contain("record struct ResponsibilityDomainId").And.Contain("IAggregateIdentifier");
        foreach (var file in new[]
        {
            "DomusMind.Modules.Calendar/Domain/Calendar/CalendarEvent.cs", "DomusMind.Modules.Lists/Domain/Lists/SharedList.cs",
            "DomusMind.Modules.Tasks/Domain/HouseholdTask.cs", "DomusMind.Modules.Tasks/Domain/Routine.cs",
        })
            File.ReadAllText(Path.Combine(RepositoryPaths.Backend, file))
                .Should().Contain("ResponsibilityDomainId? AreaId", $"{file} keeps the typed Area id (ADR-0009)");
    }
}
