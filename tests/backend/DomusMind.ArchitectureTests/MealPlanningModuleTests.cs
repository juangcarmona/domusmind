using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.MealPlanning;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.ArchitectureTests;

/// <summary>DomusMind.Modules.MealPlanning and its Contracts assembly (ADR-0023, ADR-0026, issue #474).</summary>
public sealed class MealPlanningModuleTests
{
    private const string ModuleName = "DomusMind.Modules.MealPlanning";
    private static string Module => Path.Combine(RepositoryPaths.Backend, ModuleName);
    private static string ContractsDir => Path.Combine(RepositoryPaths.Backend, ModuleName + ".Contracts");

    private static readonly string[] OtherLayers =
        ["DomusMind.Application", "DomusMind.Infrastructure", "DomusMind.Api", "DomusMind.Mcp", "DomusMind.Domain", "DomusMind.Contracts"];

    [Fact]
    public void The_module_and_its_Contracts_assembly_exist_and_are_in_the_solution()
    {
        File.Exists(Path.Combine(Module, ModuleName + ".csproj")).Should().BeTrue();
        File.Exists(Path.Combine(ContractsDir, ModuleName + ".Contracts.csproj")).Should().BeTrue();
        var solution = File.ReadAllText(Path.Combine(RepositoryPaths.Root, "DomusMind.slnx"));
        solution.Should().Contain(ModuleName + "/" + ModuleName + ".csproj");
        solution.Should().Contain(ModuleName + ".Contracts/" + ModuleName + ".Contracts.csproj");
    }

    [Fact]
    public void The_old_homes_of_the_module_are_gone()
    {
        Directory.Exists(Path.Combine(RepositoryPaths.Backend, "DomusMind.Application", "Features", "MealPlanning")).Should().BeFalse();
        Directory.Exists(Path.Combine(RepositoryPaths.Backend, "DomusMind.Domain", "MealPlanning")).Should().BeFalse();
        Directory.Exists(Path.Combine(RepositoryPaths.Backend, "DomusMind.Contracts", "MealPlanning")).Should().BeFalse();
        Directory.Exists(Path.Combine(RepositoryPaths.Backend, "DomusMind.Infrastructure", "Persistence", "Configurations", "MealPlanning")).Should().BeFalse();
        File.ReadAllLines(Path.Combine(RepositoryPaths.ArchitectureData, "modules-not-yet-moved.txt"))
            .Select(line => line.Trim()).Should().NotContain("MealPlanning");
    }

    [Fact]
    public void The_core_model_does_not_map_the_meal_planning_tables()
    {
        var coreConfigurations = Path.Combine(RepositoryPaths.Backend, "DomusMind.Infrastructure", "Persistence", "Configurations");
        var sources = RepositoryPaths.SourceFiles(coreConfigurations).Select(File.ReadAllText).ToArray();
        foreach (var table in new[] { "meal_plans", "meal_slots", "recipes", "ingredients", "weekly_templates", "meal_slot_templates" })
            sources.Should().NotContain(source => source.Contains($"ToTable(\"{table}\"", StringComparison.Ordinal));
    }

    [Fact]
    public void The_module_owns_its_schema_and_reads_no_core_context_or_other_module_data()
    {
        File.ReadAllText(Path.Combine(Module, "Persistence", "MealPlanningDbContext.cs"))
            .Should().Contain("Schema = \"mealplanning\"");
        var sources = RepositoryPaths.SourceFiles(Module)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}Migrations{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Select(File.ReadAllText).ToArray();
        sources.Should().NotContain(source => source.Contains("IDomusMindDbContext", StringComparison.Ordinal)
            || source.Contains("DomusMind.Domain.Lists", StringComparison.Ordinal)
            || source.Contains("Set<SharedList>", StringComparison.Ordinal));
    }

    [Fact]
    public void Other_layers_reach_the_module_only_through_Contracts_and_never_its_persistence()
    {
        foreach (var layer in OtherLayers)
            RepositoryPaths.SourceFiles(Path.Combine(RepositoryPaths.Backend, layer))
                .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}Migrations{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
                .Select(File.ReadAllText)
                .Should().NotContain(source => source.Contains("MealPlanningDbContext", StringComparison.Ordinal)
                    || source.Contains(ModuleName + ".Persistence", StringComparison.Ordinal),
                    $"{layer} uses Meal Planning data through its Contracts ports");
    }

    [Fact]
    public void Contracts_hold_the_models_the_event_and_the_ports_and_reference_only_the_domain()
    {
        var files = RepositoryPaths.SourceFiles(ContractsDir).Select(Path.GetFileName).ToArray();
        files.Should().Contain(["CreateMealPlanRequest.cs", "GetMealPlanResponse.cs", "ShoppingListRequested.cs",
            "IShoppingListSourceReader.cs", "IMealPlanReaders.cs"]);
        var references = System.Text.RegularExpressions.Regex.Matches(
                File.ReadAllText(Path.Combine(ContractsDir, ModuleName + ".Contracts.csproj")), "ProjectReference Include=\"[^\"]*\\\\([^\\\\\"]+)\\.csproj\"")
            .Select(match => match.Groups[1].Value);
        references.Should().BeEquivalentTo("DomusMind.Domain");
    }

    [Fact]
    public void The_module_references_no_other_module_implementation()
    {
        var csproj = File.ReadAllText(Path.Combine(Module, ModuleName + ".csproj"));
        csproj.Should().NotMatchRegex("ProjectReference Include=\"[^\"]*DomusMind\\.(Infrastructure|Api|Mcp)\\.csproj");
        System.Text.RegularExpressions.Regex.Matches(csproj, "DomusMind\\.Modules\\.([A-Za-z]+)(\\.Contracts)?\\.csproj")
            .Where(match => match.Groups[1].Value != "MealPlanning" && !match.Groups[2].Success).Should().BeEmpty();
    }

    [Fact]
    public void Every_module_command_and_query_has_exactly_one_registered_handler()
    {
        var services = new ServiceCollection();
        services.AddMealPlanningHandlers();
        var problems = new List<string>();
        var messages = typeof(MealPlanningModule).Assembly.GetTypes().Where(type => type is { IsAbstract: false, IsInterface: false }).ToArray();
        var checkedMessages = 0;
        foreach (var message in messages)
            foreach (var contract in message.GetInterfaces().Where(i => i.IsGenericType))
            {
                var definition = contract.GetGenericTypeDefinition();
                if (definition != typeof(ICommand<>) && definition != typeof(IQuery<>)) continue;
                checkedMessages++;
                var handler = (definition == typeof(ICommand<>) ? typeof(ICommandHandler<,>) : typeof(IQueryHandler<,>))
                    .MakeGenericType(message, contract.GetGenericArguments()[0]);
                var count = services.Count(descriptor => descriptor.ServiceType == handler);
                if (count != 1) problems.Add($"{message.FullName}: {count} registrations");
            }

        checkedMessages.Should().Be(18, "the module has fourteen commands and four queries");
        problems.Should().BeEmpty();
    }
}
