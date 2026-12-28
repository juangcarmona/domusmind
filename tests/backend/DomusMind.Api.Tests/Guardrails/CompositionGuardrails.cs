using System.Reflection;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform.Contracts;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Guardrails;

/// <summary>Architecture rules checked on the composed application (ADR-0022, ADR-0023, ADR-0024, ADR-0026; #574).</summary>
[Collection(ComposedAppCollection.Name)]
public sealed class CompositionGuardrails(ComposedApp app)
{
    internal static readonly string[] Rules = ["handler-registration", "module-schema", "api-controller", "one-use-case-per-handler", "agent-route-tool", "unmoved-source"];

    private static readonly Type[] HandlerInterfaces = [typeof(ICommandHandler<,>), typeof(IQueryHandler<,>)];

    /// <summary>Every DomusMind assembly the API ships with, found on disk so that an assembly nothing has loaded yet is not missed.</summary>
    private static Assembly[] ProductAssemblies() =>
        [.. Directory.GetFiles(AppContext.BaseDirectory, "DomusMind.*.dll")
            .Select(Path.GetFileNameWithoutExtension)
            .Where(name => name is "DomusMind.Application" or "DomusMind.Infrastructure" or "DomusMind.Api" || name!.StartsWith("DomusMind.Modules.", StringComparison.Ordinal))
            .Where(name => !name!.EndsWith(".Tests", StringComparison.Ordinal))
            .Select(name => Assembly.Load(name!))];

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
            .Select(table => $"{context} maps {table.Schema ?? "the default schema"}.{table.Name}");

    /// <summary>ADR-0026: a new endpoint is a use-case file in its module. The controllers that remain are listed one by one.</summary>
    [Fact]
    public void No_controller_is_added()
    {
        KnownViolations.Verify("api-controller", Concrete(ProductAssemblies()).Where(IsController).Select(type => type.FullName!));
    }

    internal static bool IsController(Type type) =>
        type.IsAssignableTo(typeof(ControllerBase)) || type.IsDefined(typeof(ApiControllerAttribute)) || type.IsDefined(typeof(ControllerAttribute));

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

    internal static bool IsAgentRoute(RouteEndpoint endpoint) =>
        ("/" + endpoint.RoutePattern.RawText!.TrimStart('/')).StartsWith("/api/agent/", StringComparison.OrdinalIgnoreCase);

    internal static bool DeclaresNoTool(RouteEndpoint endpoint) =>
        endpoint.Metadata.GetMetadata<AgentToolRequirement>() is null
        && string.IsNullOrWhiteSpace(endpoint.Metadata.GetMetadata<AgentToolExemption>()?.Reason);

    /// <summary>ADR-0023: Auth and Telegram still live in DomusMind.Application. Until they move, no file is added there.</summary>
    [Fact]
    public void No_source_is_added_to_a_module_that_has_not_moved()
    {
        var features = Path.Combine(RepositoryRoot.Path, "src", "backend", "DomusMind.Application", "Features");
        var files = Directory.Exists(features) ? Directory.GetFiles(features, "*.cs", SearchOption.AllDirectories) : [];

        KnownViolations.Verify("unmoved-source", files.Select(file => Path.GetRelativePath(features, file).Replace('\\', '/')));
    }
}
