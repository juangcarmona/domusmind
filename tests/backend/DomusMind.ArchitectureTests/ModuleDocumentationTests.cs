namespace DomusMind.ArchitectureTests;

/// <summary>Documentation claims about the first moved module and the unmoved modules match the code (ADR-0023, ADR-0024).</summary>
public sealed class ModuleDocumentationTests
{
    private static string Doc(params string[] parts) =>
        File.ReadAllText(Path.Combine(new[] { RepositoryPaths.Root, "docs", "architecture" }.Concat(parts).ToArray()));

    private static string Enforcement => Doc("08-crosscutting-concepts", "architecture-enforcement.md");
    private static string BuildingBlocks => Doc("05-building-block-view", "README.md");
    private static string Debt => Doc("11-risks-and-technical-debt", "README.md");

    private static string[] Unmoved() => File.ReadAllLines(Path.Combine(RepositoryPaths.ArchitectureData, "modules-not-yet-moved.txt"))
        .Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith('#')).ToArray();

    [Fact]
    public void Enforcement_page_names_the_first_moved_module_and_no_longer_calls_the_rules_vacuous()
    {
        Enforcement.Should().Contain("DomusMind.Modules.Languages");
        Enforcement.Should().NotContain("vacuous");
        Enforcement.Should().NotContain("Today only layer projects exist");
    }

    [Fact]
    public void Enforcement_page_lists_every_unmoved_module_from_the_baseline_file()
    {
        foreach (var module in Unmoved())
        {
            Enforcement.Should().Contain($"`{module}`", $"the unmoved module {module} is listed in the enforcement page");
        }

        Unmoved().Should().NotContain("Languages");
    }

    [Fact]
    public void Building_block_view_describes_Languages_as_its_own_assembly_with_a_Contracts_assembly()
    {
        BuildingBlocks.Should().Contain("DomusMind.Modules.Languages.Contracts");
        BuildingBlocks.Should().NotContain("`Languages` (supported UI languages)");
    }

    [Fact]
    public void Debt_page_records_the_operator_copy_step_and_the_Testcontainers_gap()
    {
        Debt.Should().Contain("real-data copy");
        Debt.Should().Contain("Testcontainers");
        Debt.Should().Contain("transaction step");
    }

    [Fact]
    public void Crosscutting_concepts_names_the_languages_schema()
    {
        Doc("08-crosscutting-concepts", "README.md").Should().Contain("`languages` schema");
    }
}
