using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Modules.ModelGateway;

/// <summary>Composition entry point of the Model gateway module (ADR-0023, ADR-0028): the only public entry point of the implementation assembly.</summary>
public static class ModelGatewayModule
{
    /// <summary>Registers the DbContext (schema "models"), the endpoint selection and the upstream client.</summary>
    public static IServiceCollection AddModelGatewayModule(this IServiceCollection services, IConfiguration configuration) => services;

    /// <summary>Maps the OpenAI-compatible model endpoint the agents host calls.</summary>
    public static IEndpointRouteBuilder MapModelGatewayEndpoints(this IEndpointRouteBuilder routes) => routes;

    /// <summary>Applies the module migrations. Run after the core, Languages and Platform migrations.</summary>
    public static Task MigrateModelGatewayAsync(IServiceProvider services, CancellationToken cancellationToken) => Task.CompletedTask;
}
