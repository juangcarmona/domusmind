using System.Reflection;
using System.Text.RegularExpressions;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform.Contracts;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Guardrails;

/// <summary>Architecture rules checked on the composed application (ADR-0022, ADR-0023, ADR-0024, ADR-0026; #574).</summary>
[Collection(ComposedAppCollection.Name)]
public sealed partial class CompositionGuardrails(ComposedApp app)
{
    internal static readonly string[] Rules = ["handler-registration", "module-schema", "controller-action", "one-use-case-per-handler", "agent-route-tool", "unmoved-source"];

    private static readonly Type[] HandlerInterfaces = [typeof(ICommandHandler<,>), typeof(IQueryHandler<,>)];

    /// <summary>Every assembly of the API, found on disk so that one nothing has loaded yet is not missed.</summary>
    private static Assembly[] ProductAssemblies() =>
        [.. Directory.GetFiles(AppContext.BaseDirectory, "DomusMind.*.dll")
            .Select(file => Path.GetFileNameWithoutExtension(file)!)
            .Where(name => !name.EndsWith(".Tests", StringComparison.Ordinal) && !OtherPrograms.Contains(name))
            .Select(Assembly.Load)];

    /// <summary>Programs of their own that the tests also reference; their parts are not composed by the API.</summary>
    private static readonly string[] OtherPrograms = ["DomusMind.Agents.Host", "DomusMind.Dev.ModelStub", "DomusMind.Node", "DomusMind.AppHost"];

    private static IEnumerable<Type> Concrete(IEnumerable<Assembly> assemblies) =>
        assemblies.SelectMany(assembly => assembly.GetTypes()).Where(type => type is { IsAbstract: false, IsInterface: false });

    [Fact]
    public void The_scan_covers_every_module_project_in_the_repository()
    {
        var projects = Directory.GetFiles(Path.Combine(RepositoryRoot.Path, "src", "backend"), "DomusMind.Modules.*.csproj", SearchOption.AllDirectories)
            .Select(Path.GetFileNameWithoutExtension);

        projects.Should().NotBeEmpty().And.BeSubsetOf(ProductAssemblies().Select(assembly => assembly.GetName().Name));
    }

    [Fact]
    public void Every_command_and_query_has_exactly_one_registered_handler()
    {
        var messages = Concrete(ProductAssemblies()).Where(type => HandlerContracts(type).Any()).ToArray();
        messages.Length.Should().BeGreaterThan(200, "an empty scan would prove nothing");

        KnownViolations.Verify("handler-registration", WronglyRegistered(messages, app.Registrations));
    }

    internal static IEnumerable<string> WronglyRegistered(IEnumerable<Type> messages, IReadOnlyCollection<ServiceDescriptor> services) =>
        from message in messages
        from contract in HandlerContracts(message)
        let count = services.Count(service => service.ServiceType == contract)
        where count != 1
        select $"{message.FullName} has {count} handlers";

    private static IEnumerable<Type> HandlerContracts(Type message) =>
        from contract in message.GetInterfaces()
        where contract.IsGenericType
        let definition = contract.GetGenericTypeDefinition()
        where definition == typeof(ICommand<>) || definition == typeof(IQuery<>)
        select (definition == typeof(ICommand<>) ? typeof(ICommandHandler<,>) : typeof(IQueryHandler<,>)).MakeGenericType(message, contract.GenericTypeArguments[0]);

    [Fact]
    public void Every_module_maps_only_its_own_schema()
    {
        var contexts = Concrete(ProductAssemblies()).Where(type => type.IsAssignableTo(typeof(DbContext))).ToArray();
        contexts.Length.Should().BeGreaterThan(10, "an empty scan would prove nothing");
        using var scope = app.Services.CreateScope();

        KnownViolations.Verify("module-schema", contexts.SelectMany(type =>
            ForeignTables(type.Name, OwnSchema(type.Assembly), ((DbContext)scope.ServiceProvider.GetRequiredService(type)).Model)));
    }

    /// <summary>The module name, except where an ADR names another schema. The core context owns the default schema.</summary>
    private static string? OwnSchema(Assembly assembly) => assembly.GetName().Name switch
    {
        "DomusMind.Infrastructure" => null,
        "DomusMind.Modules.ModelGateway" => "models", // ADR-0028
        var name => name!["DomusMind.Modules.".Length..].ToLowerInvariant(),
    };

    internal static IEnumerable<string> ForeignTables(string context, string? ownSchema, IModel model) =>
        model.GetEntityTypes()
            .SelectMany(entity => new[] { (Name: entity.GetTableName(), Schema: entity.GetSchema()), (Name: entity.GetViewName(), Schema: entity.GetViewSchema()) })
            .Where(table => table.Name is not null && table.Schema != ownSchema && !(ownSchema is null && table.Schema == "public"))
            .Select(table => $"{context} maps {table.Schema ?? "the default schema"}.{table.Name}")
            .Concat(model.GetEntityTypes().Where(entity => entity.GetSqlQuery() is not null).Select(entity => $"{context} reads {entity.ShortName()} with its own SQL"));

    /// <summary>ADR-0026: a new endpoint is a use-case file in its module. MVC itself says which controller actions exist.</summary>
    [Fact]
    public void No_controller_action_is_added()
    {
        var actions = app.Services.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items.OfType<ControllerActionDescriptor>().ToArray();
        actions.Should().NotBeEmpty("an empty MVC action scan would prove nothing");

        KnownViolations.Verify("controller-action", ControllerActionSubjects(actions));
    }

    internal static IEnumerable<string> ControllerActionSubjects(IEnumerable<ControllerActionDescriptor> actions) =>
        actions.Select(action => $"{action.ControllerName}.{action.MethodInfo.Name}");

    [Fact]
    public void A_handler_serves_one_use_case()
    {
        var handlers = Concrete(ProductAssemblies()).Where(type => HandledMessages(type) > 0).ToArray();
        handlers.Length.Should().BeGreaterThan(200, "an empty scan would prove nothing");

        KnownViolations.Verify("one-use-case-per-handler", handlers.Where(type => HandledMessages(type) > 1).Select(type => $"{type.FullName} serves {HandledMessages(type)}"));
    }

    internal static int HandledMessages(Type type) =>
        type.GetInterfaces().Count(contract => contract.IsGenericType && HandlerInterfaces.Contains(contract.GetGenericTypeDefinition()));

    /// <summary>ADR-0022: the core enforces the tools of a work item on every call, so each agent route says which tool it needs.</summary>
    [Fact]
    public void Every_agent_route_declares_the_tool_it_needs()
    {
        var routes = app.Endpoints.Where(IsAgentRoute).ToArray();
        routes.Length.Should().BeGreaterThan(15, "an empty scan would prove nothing");

        KnownViolations.Verify("agent-route-tool", routes.Where(DeclaresNoTool).Select(EndpointName.Of));
    }

    /// <summary>By its path or by its policy, so that another path does not hide a route the agents host calls.</summary>
    internal static bool IsAgentRoute(RouteEndpoint endpoint) =>
        endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Any(data => AccessGuardrails.AgentPolicies.Contains(data.Policy))
        || ("/" + endpoint.RoutePattern.RawText!.TrimStart('/')).StartsWith("/api/agent/", StringComparison.OrdinalIgnoreCase);

    internal static bool DeclaresNoTool(RouteEndpoint endpoint) =>
        endpoint.Metadata.GetMetadata<AgentToolRequirement>() is null
        && string.IsNullOrWhiteSpace(endpoint.Metadata.GetMetadata<AgentToolExemption>()?.Reason);

    /// <summary>ADR-0023: what is left in DomusMind.Application moves to a module. Only its abstractions, which every module uses, may grow.</summary>
    [Fact]
    public void No_source_is_added_to_the_application_layer()
    {
        var project = Path.Combine(RepositoryRoot.Path, "src", "backend", "DomusMind.Application");
        var files = Directory.GetFiles(project, "*.cs", SearchOption.AllDirectories).Select(file => Path.GetRelativePath(project, file).Replace('\\', '/'));

        KnownViolations.Verify("unmoved-source", files.Where(file => file.Split('/')[0] is not ("Abstractions" or "obj" or "bin")));
    }

    /// <summary>A guardrail that does not run protects nothing.</summary>
    [Fact]
    public void No_guardrail_is_skipped()
    {
        var facts = typeof(CompositionGuardrails).Assembly.GetTypes().Where(type => type.Namespace == typeof(CompositionGuardrails).Namespace)
            .SelectMany(type => type.GetMethods()).SelectMany(method => method.GetCustomAttributes<FactAttribute>(), (method, fact) => (method, fact)).ToArray();

        facts.Length.Should().BeGreaterThan(30);
        facts.Where(item => item.fact.Skip is not null).Select(item => item.method.Name).Should().BeEmpty();
    }

    /// <summary>A middleware branch answers requests that no endpoint, policy or access declaration describes.</summary>
    [Fact]
    public void Requests_are_answered_only_by_endpoints()
    {
        var sources = Directory.GetFiles(Path.Combine(RepositoryRoot.Path, "src", "backend"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(file => !OtherPrograms.Any(program => file.Contains($"{Path.DirectorySeparatorChar}{program}{Path.DirectorySeparatorChar}", StringComparison.Ordinal)));

        sources.Where(file => BranchesThePipeline(File.ReadAllText(file))).Select(Path.GetFileName).Should().BeEmpty("map an endpoint instead of a middleware branch");
    }

    internal static bool BranchesThePipeline(string source) => Branch().IsMatch(source);

    [GeneratedRegex(@"\.(?:Map|MapWhen|UseWhen)\s*\(\s*(?:""/|new PathString|\w+\s*=>)|\.Run\s*\(\s*(?:async\s+)?\(?\w+\)?\s*=>")]
    private static partial Regex Branch();
}
