using DomusMind.Modules.ModelGateway;
using DomusMind.Modules.ModelGateway.Contracts;
using FluentAssertions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Options;

namespace DomusMind.Api.Tests.ModelGateway;

/// <summary>What members are told about the models is what the gateway would really use.</summary>
public sealed class ModelsInUseTests
{
    private static readonly ModelEndpointOptions Local = Endpoint("home", EndpointKind.Local, "chat-model", "embedding-model");
    private static readonly ModelEndpointOptions Hosted = Endpoint("cloud", EndpointKind.Hosted, "hosted-model");

    [Fact]
    public void The_configured_chat_model_is_the_one_in_use() =>
        List("chat-model", Local, Hosted).Should().Equal(new ModelInUse("home", "chat-model", IsLocal: true));

    [Fact]
    public void A_hosted_model_that_nobody_can_select_is_not_in_use() => List("hosted-model", Local, Hosted).Should().BeEmpty();

    [Fact]
    public void Without_a_chat_model_every_allowed_model_is_listed_except_the_one_that_only_indexes() =>
        List("", Local, Hosted).Should().Equal(new ModelInUse("home", "chat-model", IsLocal: true));

    private static IReadOnlyList<ModelInUse> List(string chatModel, params ModelEndpointOptions[] endpoints)
    {
        var options = Options.Create(new ModelGatewayOptions { Endpoints = [.. endpoints], ChatModel = chatModel, EmbeddingModel = "embedding-model" });
        return new GetModelsInUse.ModelsInUse(new EndpointSelection(options, new HostingEnvironment { EnvironmentName = Environments.Production }), options).List();
    }

    private static ModelEndpointOptions Endpoint(string name, EndpointKind kind, params string[] models) =>
        new() { Name = name, BaseUrl = "http://models.example.test/v1", Kind = kind, Models = [.. models] };
}
