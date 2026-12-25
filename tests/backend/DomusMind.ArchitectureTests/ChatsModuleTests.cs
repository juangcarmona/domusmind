using System.Xml.Linq;

namespace DomusMind.ArchitectureTests;

/// <summary>DomusMind.Modules.Chats and its Contracts assembly (ADR-0023, ADR-0024, ADR-0026).</summary>
public sealed class ChatsModuleTests
{
    private const string Name = "DomusMind.Modules.Chats";
    private static string Module => Path.Combine(RepositoryPaths.Backend, Name);
    private static string Contracts => Path.Combine(RepositoryPaths.Backend, Name + ".Contracts");

    private static string[] References(string csproj) =>
        XDocument.Load(csproj).Descendants().Where(e => e.Name.LocalName == "ProjectReference")
            .Select(e => Path.GetFileNameWithoutExtension(((string?)e.Attribute("Include") ?? string.Empty).Replace('\\', '/')))
            .ToArray();

    [Fact]
    public void The_module_and_its_Contracts_assembly_exist_and_are_in_the_solution()
    {
        File.Exists(Path.Combine(Module, Name + ".csproj")).Should().BeTrue();
        File.Exists(Path.Combine(Contracts, Name + ".Contracts.csproj")).Should().BeTrue();
        var solution = File.ReadAllText(Path.Combine(RepositoryPaths.Root, "DomusMind.slnx"));
        solution.Should().Contain(Name + "/" + Name + ".csproj").And.Contain(Name + ".Contracts/" + Name + ".Contracts.csproj");
    }

    [Fact]
    public void The_module_has_no_controller_and_references_no_other_module_or_Infrastructure()
    {
        RepositoryPaths.SourceFiles(Module).Select(File.ReadAllText)
            .Should().NotContain(source => source.Contains("ControllerBase", StringComparison.Ordinal));
        var references = References(Path.Combine(Module, Name + ".csproj"));
        references.Should().Contain(Name + ".Contracts").And.NotContain("DomusMind.Infrastructure");
        references.Where(r => r.StartsWith("DomusMind.Modules.", StringComparison.Ordinal) && !r.EndsWith(".Contracts", StringComparison.Ordinal))
            .Should().BeEmpty();
    }

    [Fact]
    public void The_core_model_does_not_map_the_moved_chat_tables()
    {
        var persistence = Path.Combine(RepositoryPaths.Backend, "DomusMind.Infrastructure", "Persistence");
        RepositoryPaths.SourceFiles(persistence).Where(file => !file.Contains("Migrations", StringComparison.Ordinal))
            .Select(File.ReadAllText).Should().NotContain(source =>
                source.Contains("ToTable(\"chat_threads\"", StringComparison.Ordinal)
                || source.Contains("ToTable(\"chat_messages\"", StringComparison.Ordinal)
                || source.Contains("ToTable(\"assistant_provider_routes\"", StringComparison.Ordinal)
                || source.Contains("Domain.Chats.", StringComparison.Ordinal));
    }

    [Fact]
    public void The_module_owns_its_schema_and_reads_household_data_through_ports()
    {
        File.ReadAllText(Path.Combine(Module, "Persistence", "ChatsDbContext.cs")).Should().Contain("Schema = \"chats\"");
        RepositoryPaths.SourceFiles(Module).Select(File.ReadAllText).Should().NotContain(source =>
            source.Contains("IDomusMindDbContext", StringComparison.Ordinal)
            || source.Contains("Domain.Family.Family>", StringComparison.Ordinal)
            || source.Contains("DomusMind.Infrastructure", StringComparison.Ordinal));
        File.ReadAllText(Path.Combine(Module, "ChatAccess.cs")).Should().Contain("IChatHouseholdMembers");
    }

    [Fact]
    public void No_layer_project_keeps_the_Chat_use_cases_the_controller_or_the_thread_and_message_aggregates()
    {
        var application = Path.Combine(RepositoryPaths.Backend, "DomusMind.Application", "Features", "Chats");
        foreach (var moved in new[] { "AnswerAssistant", "Assistant", "ConfigureAssistantProviders", "CreateChatThread", "GetChatMessages", "GetChatThreads", "PostChatMessage" })
            Directory.Exists(Path.Combine(application, moved)).Should().BeFalse($"{moved} moved to the module");
        File.Exists(Path.Combine(RepositoryPaths.Backend, "DomusMind.Api", "Controllers", "ChatsController.cs")).Should().BeFalse();
        Directory.Exists(Path.Combine(RepositoryPaths.Backend, "DomusMind.Domain", "Chats")).Should().BeFalse();
        foreach (var project in new[] { "DomusMind.Application", "DomusMind.Infrastructure", "DomusMind.Mcp", "DomusMind.Api" })
            RepositoryPaths.SourceFiles(Path.Combine(RepositoryPaths.Backend, project))
                .Where(file => !file.Contains("Migrations", StringComparison.Ordinal)).Select(File.ReadAllText)
                .Should().NotContain(source => source.Contains("Set<ChatThread>", StringComparison.Ordinal)
                    || source.Contains("Set<ChatMessage>", StringComparison.Ordinal)
                    || source.Contains("AssistantProviderRouteRecord", StringComparison.Ordinal),
                    $"{project} must reach Chat data through the Contracts ports");
    }

    [Fact]
    public void Other_modules_use_Contracts_and_never_the_Chats_persistence()
    {
        var modules = Directory.GetDirectories(RepositoryPaths.Backend, "DomusMind.Modules.*")
            .Where(directory => directory != Module && !directory.EndsWith(".Contracts", StringComparison.Ordinal));
        foreach (var directory in modules)
            RepositoryPaths.SourceFiles(directory).Select(File.ReadAllText)
                .Should().NotContain(source => source.Contains("DomusMind.Modules.Chats.Persistence", StringComparison.Ordinal));
    }

    [Fact]
    public void The_assistant_proposal_event_stays_event_based_through_Contracts()
    {
        File.ReadAllText(Path.Combine(Contracts, "AssistantProposalRequested.cs")).Should().Contain("IDomainEvent");
        References(Path.Combine(RepositoryPaths.Backend, "DomusMind.Modules.Inbox", "DomusMind.Modules.Inbox.csproj"))
            .Should().Contain(Name + ".Contracts").And.NotContain(Name);
    }
}
