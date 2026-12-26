using System.Xml.Linq;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Family;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.ArchitectureTests;

/// <summary>The Family module (ADR-0023, ADR-0024, ADR-0026): own assembly and schema, reached only through its Contracts.</summary>
public sealed class FamilyModuleTests
{
    private static string Module => Path.Combine(RepositoryPaths.Backend, "DomusMind.Modules.Family");

    private static bool IsMigration(string file) =>
        file.Contains($"{Path.DirectorySeparatorChar}Migrations{Path.DirectorySeparatorChar}", StringComparison.Ordinal);

    [Fact]
    public void The_core_model_does_not_map_household_tables()
    {
        var coreConfigurations = Path.Combine(RepositoryPaths.Backend, "DomusMind.Infrastructure", "Persistence");
        RepositoryPaths.SourceFiles(coreConfigurations)
            .Where(file => !IsMigration(file))
            .Select(File.ReadAllText)
            .Should().NotContain(source => source.Contains("ToTable(\"families\"", StringComparison.Ordinal)
                || source.Contains("ToTable(\"family_members\"", StringComparison.Ordinal)
                || source.Contains("DbSet<Family>", StringComparison.Ordinal));
    }

    [Fact]
    public void The_module_owns_its_schema_and_does_not_use_the_core_context()
    {
        File.ReadAllText(Path.Combine(Module, "Persistence", "FamilyDbContext.cs")).Should().Contain("Schema = \"family\"");
        RepositoryPaths.SourceFiles(Module).Select(File.ReadAllText)
            .Should().NotContain(source => source.Contains("IDomusMindDbContext", StringComparison.Ordinal)
                || source.Contains("DomusMind.Infrastructure", StringComparison.Ordinal));
    }

    [Fact]
    public void Core_projects_reference_only_the_Family_contracts_and_the_Api_composes_the_module()
    {
        foreach (var project in new[] { "DomusMind.Application", "DomusMind.Infrastructure", "DomusMind.Mcp" })
        {
            var csproj = Path.Combine(RepositoryPaths.Backend, project, project + ".csproj");
            if (!File.Exists(csproj)) continue;
            var references = XDocument.Load(csproj).Descendants()
                .Where(e => e.Name.LocalName == "ProjectReference")
                .Select(e => (string)e.Attribute("Include")!).ToArray();
            references.Should().NotContain(reference => reference.EndsWith("DomusMind.Modules.Family.csproj", StringComparison.Ordinal),
                $"{project} must reach Family through its Contracts assembly");
        }
    }

    [Fact]
    public void Other_production_code_does_not_use_family_aggregate_or_persistence_types()
    {
        foreach (var directory in Directory.GetDirectories(RepositoryPaths.Backend, "DomusMind.*")
                     .Where(directory => directory != Module && !directory.EndsWith(".Family.Contracts", StringComparison.Ordinal)))
        {
            RepositoryPaths.SourceFiles(directory)
                .Where(file => !IsMigration(file))
                .Select(File.ReadAllText)
                .Should().NotContain(source => source.Contains("DomusMind.Domain.Family.Family;", StringComparison.Ordinal)
                    || source.Contains("DomusMind.Domain.Family.ValueObjects", StringComparison.Ordinal)
                    || source.Contains("DomusMind.Modules.Family.Persistence", StringComparison.Ordinal),
                    $"{Path.GetFileName(directory)} must use the Family Contracts ports");
        }
    }

    [Fact]
    public void Every_family_command_and_query_has_exactly_one_registered_handler()
    {
        var services = new ServiceCollection();
        services.AddFamilyModule();
        var assembly = typeof(FamilyModule).Assembly;
        var problems = new List<string>();
        var messages = assembly.GetTypes().Where(type => type is { IsAbstract: false, IsInterface: false });
        foreach (var message in messages)
        {
            foreach (var contract in message.GetInterfaces().Where(i => i.IsGenericType))
            {
                var definition = contract.GetGenericTypeDefinition();
                if (definition != typeof(ICommand<>) && definition != typeof(IQuery<>)) continue;
                var handler = (definition == typeof(ICommand<>) ? typeof(ICommandHandler<,>) : typeof(IQueryHandler<,>))
                    .MakeGenericType(message, contract.GetGenericArguments()[0]);
                var count = services.Count(descriptor => descriptor.ServiceType == handler);
                if (count != 1) problems.Add($"{message.FullName}: {count} registrations");
            }
        }

        problems.Should().BeEmpty();
    }
}
