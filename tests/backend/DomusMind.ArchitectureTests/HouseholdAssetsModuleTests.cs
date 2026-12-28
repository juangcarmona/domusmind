namespace DomusMind.ArchitectureTests;

public sealed class HouseholdAssetsModuleTests
{
    private static string Module => Path.Combine(RepositoryPaths.Backend, "DomusMind.Modules.HouseholdAssets");

    [Fact]
    public void The_core_model_does_not_map_asset_tables()
    {
        var coreConfigurations = Path.Combine(RepositoryPaths.Backend, "DomusMind.Infrastructure", "Persistence", "Configurations");
        RepositoryPaths.SourceFiles(coreConfigurations)
            .Select(File.ReadAllText)
            .Should().NotContain(source => source.Contains("ToTable(\"household_assets\"", StringComparison.Ordinal)
                || source.Contains("ToTable(\"household_asset_locations\"", StringComparison.Ordinal));
    }

    [Fact]
    public void The_module_owns_its_context_and_reads_other_contexts_through_a_port()
    {
        var context = File.ReadAllText(Path.Combine(Module, "Persistence", "HouseholdAssetsDbContext.cs"));
        context.Should().Contain("Schema = \"householdassets\"");
        var sources = RepositoryPaths.SourceFiles(Module).Select(File.ReadAllText).ToArray();
        sources.Should().NotContain(source => source.Contains("IDomusMindDbContext", StringComparison.Ordinal)
            || source.Contains("Set<ResponsibilityDomain>", StringComparison.Ordinal));
        File.ReadAllText(Path.Combine(Module, "AssetAccess.cs")).Should().Contain("IAssetReferenceReader");
    }

    [Fact]
    public void Other_production_modules_use_the_contracts_port_for_asset_reads()
    {
        var modules = Directory.GetDirectories(RepositoryPaths.Backend, "DomusMind.Modules.*")
            .Where(directory => directory != Module && !directory.EndsWith(".Contracts", StringComparison.Ordinal));
        foreach (var directory in modules)
            RepositoryPaths.SourceFiles(directory).Select(File.ReadAllText)
                .Should().NotContain(source => source.Contains("DomusMind.Modules.HouseholdAssets.Persistence", StringComparison.Ordinal));
    }
}
