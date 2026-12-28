using System.Reflection;
using System.Xml.Linq;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Tasks;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.ArchitectureTests;

/// <summary>The Tasks module (ADR-0023, ADR-0024, ADR-0026): own assembly and schema, reached only through its Contracts.</summary>
public sealed class TasksModuleTests
{
    private static string Module => Path.Combine(RepositoryPaths.Backend, "DomusMind.Modules.Tasks");

    [Fact]
    public void The_core_model_does_not_map_task_tables()
    {
        var coreConfigurations = Path.Combine(RepositoryPaths.Backend, "DomusMind.Infrastructure", "Persistence");
        RepositoryPaths.SourceFiles(coreConfigurations)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}Migrations{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Select(File.ReadAllText)
            .Should().NotContain(source => source.Contains("ToTable(\"household_tasks\"", StringComparison.Ordinal)
                || source.Contains("ToTable(\"routines\"", StringComparison.Ordinal)
                || source.Contains("HouseholdTask", StringComparison.Ordinal));
    }

    [Fact]
    public void The_module_owns_its_schema_and_does_not_use_the_core_context()
    {
        File.ReadAllText(Path.Combine(Module, "Persistence", "TasksDbContext.cs")).Should().Contain("Schema = \"tasks\"");
        RepositoryPaths.SourceFiles(Module).Select(File.ReadAllText)
            .Should().NotContain(source => source.Contains("IDomusMindDbContext", StringComparison.Ordinal)
                || source.Contains("Set<ResponsibilityDomain>", StringComparison.Ordinal)
                || source.Contains("DomusMind.Infrastructure", StringComparison.Ordinal));
    }

    [Fact]
    public void Core_projects_reference_only_the_Tasks_contracts_and_the_Api_composes_the_module()
    {
        foreach (var project in new[] { "DomusMind.Application", "DomusMind.Infrastructure", "DomusMind.Mcp" })
        {
            var references = XDocument.Load(Path.Combine(RepositoryPaths.Backend, project, project + ".csproj")).Descendants()
                .Where(e => e.Name.LocalName == "ProjectReference")
                .Select(e => (string)e.Attribute("Include")!).ToArray();
            references.Should().NotContain(reference => reference.EndsWith("DomusMind.Modules.Tasks.csproj", StringComparison.Ordinal),
                $"{project} must reach Tasks through its Contracts assembly");
        }
    }

    [Fact]
    public void Other_production_code_does_not_use_task_domain_or_persistence_types()
    {
        foreach (var directory in Directory.GetDirectories(RepositoryPaths.Backend, "DomusMind.*")
                     .Where(directory => directory != Module && !directory.EndsWith(".Tasks.Contracts", StringComparison.Ordinal)))
        {
            RepositoryPaths.SourceFiles(directory)
                .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}Migrations{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
                .Select(File.ReadAllText)
                .Should().NotContain(source => source.Contains("DomusMind.Domain.Tasks", StringComparison.Ordinal)
                    || source.Contains("DomusMind.Modules.Tasks.Persistence", StringComparison.Ordinal),
                    $"{Path.GetFileName(directory)} must use the Tasks Contracts port");
        }
    }

    [Fact]
    public void Every_task_command_and_query_has_exactly_one_registered_handler()
    {
        var services = new ServiceCollection();
        services.AddTasksModule();
        var assembly = typeof(TasksModule).Assembly;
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
        assembly.GetTypes().Count(type => type.GetInterfaces().Any(i => i.IsGenericType
            && i.GetGenericTypeDefinition() == typeof(ICommand<>))).Should().Be(12);
    }
}
