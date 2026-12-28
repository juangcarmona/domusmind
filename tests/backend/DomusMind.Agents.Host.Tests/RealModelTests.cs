using DomusMind.Agents.Contracts;
using DomusMind.Api.Tests.ModelGateway;
using DomusMind.Api.Tests.Platform;
using FluentAssertions;

namespace DomusMind.Agents.Host.Tests;

/// <summary>Runs only when a real model endpoint is supplied; it is the one deliberate skip of this project.</summary>
public sealed class RealModelFactAttribute : FactAttribute
{
    public const string EndpointVariable = "DOMUSMIND_REAL_MODEL_ENDPOINT";
    public const string KeyVariable = "DOMUSMIND_REAL_MODEL_KEY";
    public const string ModelVariable = "DOMUSMIND_REAL_MODEL";

    public RealModelFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(EndpointVariable)))
            Skip = $"Set {EndpointVariable} (an OpenAI-compatible base URL ending in /v1), {KeyVariable} and {ModelVariable} to run against a real model.";
    }
}

public sealed class RealModelTests(AgentApiDatabase coreDatabase, AgentsDatabase agentsDatabase)
    : IClassFixture<AgentApiDatabase>, IClassFixture<AgentsDatabase>
{
    [RealModelFact]
    public async Task A_real_model_answers_and_the_request_says_it_was_a_real_model()
    {
        var model = Environment.GetEnvironmentVariable(RealModelFactAttribute.ModelVariable) ?? "default";
        var endpoint = new EndpointSetting(
            "real-model",
            Environment.GetEnvironmentVariable(RealModelFactAttribute.EndpointVariable)!,
            [model],
            ApiKey: Environment.GetEnvironmentVariable(RealModelFactAttribute.KeyVariable) ?? "not-needed");
        await using var trip = await RoundTrip.StartAsync(coreDatabase, agentsDatabase, new RoundTripOptions(Upstream: new HttpClientHandler(), Endpoint: endpoint, Model: model));
        var id = await trip.Core.PostRequestAsync(trip.Member, "Say hello in one short sentence.");
        await trip.StartHostAsync();

        var answer = await trip.WaitForStatusAsync(id, "completed", TimeSpan.FromSeconds(80));

        answer.GetProperty("answeredBy").GetProperty("kind").GetString().Should().Be(AnsweredByKinds.Real);
        answer.GetProperty("answer").GetString().Should().NotBeNullOrWhiteSpace().And.NotStartWith("STUB: ");
    }
}
