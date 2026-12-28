using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.DependencyInjection;
using DomusMind.Modules.Inbox;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.ArchitectureTests;

public sealed class HandlerRegistrationTests
{
    private static readonly System.Reflection.Assembly Application = typeof(ApplicationServices).Assembly;

    private static IEnumerable<Type> ClosedInterfaces(Type message)
    {
        foreach (var iface in message.GetInterfaces().Where(i => i.IsGenericType))
        {
            var definition = iface.GetGenericTypeDefinition();
            if (definition == typeof(ICommand<>) || definition == typeof(IQuery<>))
            {
                yield return iface;
            }
        }
    }

    private static Type HandlerServiceType(Type message, Type messageInterface)
    {
        var response = messageInterface.GetGenericArguments()[0];
        var handler = messageInterface.GetGenericTypeDefinition() == typeof(ICommand<>)
            ? typeof(ICommandHandler<,>)
            : typeof(IQueryHandler<,>);
        return handler.MakeGenericType(message, response);
    }

    [Fact]
    public void Every_command_and_query_has_exactly_one_registered_handler()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddInboxHandlers();

        var problems = new List<string>();
        var messages = Application.GetTypes().Where(t => t is { IsAbstract: false, IsInterface: false });
        foreach (var message in messages)
        {
            foreach (var iface in ClosedInterfaces(message))
            {
                var serviceType = HandlerServiceType(message, iface);
                var count = services.Count(d => d.ServiceType == serviceType);
                if (count != 1)
                {
                    problems.Add($"{message.FullName}: {count} registrations of {serviceType.Name}");
                }
            }
        }

        problems.Should().BeEmpty("a missing registration must fail the tests, not a request (ADR-0024)");
    }

    [Fact]
    public void The_scan_finds_commands_and_queries()
    {
        var count = Application.GetTypes().Count(t => t is { IsAbstract: false, IsInterface: false } && ClosedInterfaces(t).Any());
        count.Should().BeGreaterThan(10, "an empty scan would make the registration test vacuous");
    }
}
