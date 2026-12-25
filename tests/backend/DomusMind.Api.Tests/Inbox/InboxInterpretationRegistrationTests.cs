using DomusMind.Application.Features.Inbox;
using DomusMind.Modules.Inbox;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Inbox;

public sealed class InboxInterpretationRegistrationTests
{
    [Fact]
    public void Module_registers_both_existing_provider_protocols()
    {
        using var services = new ServiceCollection().AddInboxInterpretation().BuildServiceProvider();
        using var scope = services.CreateScope();

        scope.ServiceProvider.GetServices<IInboxInterpreterProvider>()
            .Select(provider => provider.Protocol)
            .Should().BeEquivalentTo(["Ollama", "OpenAICompatible"]);
    }
}
