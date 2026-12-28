using DomusMind.Modules.Platform.Agents;
using FluentAssertions;
using Microsoft.Extensions.Options;

namespace DomusMind.Platform.Tests;

/// <summary>A token names the client it was issued to; after the client id changes, old tokens stop working at once.</summary>
public sealed class AgentTokensTests
{
    private const string Key = "a-test-only-work-token-key-longer-than-32-bytes";

    private static AgentTokens Tokens(string clientId) =>
        new(Options.Create(new AgentHostOptions { ClientId = clientId, ClientSecret = "secret", WorkTokenKey = Key }), TimeProvider.System);

    [Fact]
    public void A_token_of_a_previous_client_id_is_refused_with_the_same_key()
    {
        var token = Tokens("agents-host").IssueClient("agents-host");

        Tokens("agents-host").Validate(token).Should().NotBeNull();
        Tokens("agents-host-2").Validate(token).Should().BeNull();
    }
}
