using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.ModelGateway.Contracts;
using DomusMind.Modules.ModelGateway.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DomusMind.Modules.ModelGateway;

/// <summary>Composition entry point of the Model gateway module (ADR-0023, ADR-0028): the only public entry point of the implementation assembly.</summary>
public static class ModelGatewayModule
{
    /// <summary>Registers the DbContext (schema "models"), the endpoint selection and the upstream client.</summary>
    public static IServiceCollection AddModelGatewayModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ModelGatewayOptions>(configuration.GetSection(ModelGatewayOptions.Section));
        services.TryAddSingleton(TimeProvider.System);
        services.AddDbContext<ModelGatewayDbContext>(options =>
            ModelGatewayPersistence.Configure(options, configuration.GetConnectionString("domusmind")));
        services.AddHttpClient(UpstreamModelClient.ClientName, client => client.Timeout = Timeout.InfiniteTimeSpan);
        services.AddScoped<EndpointSelection>();
        services.AddScoped<UpstreamModelClient>();
        services.AddScoped<IModelsInUse, GetModelsInUse.ModelsInUse>();
        services.AddScoped<IQueryHandler<GetModelsInUse.Query, IReadOnlyList<ModelInUse>?>, GetModelsInUse.Handler>();
        services.AddScoped<IModelAnswers, ModelAnswers>();
        services.AddScoped<ILocalEmbeddings, LocalEmbeddings>();
        services.AddScoped<ILocalDocumentModel, LocalDocumentModel>();
        services.AddScoped<WorkChatCompletion>();
        services.AddScoped<IWorkChatCompletion>(sp => sp.GetRequiredService<WorkChatCompletion>());
        services.AddScoped<ICommandHandler<ChatCompletion.Command, GatewayResult>, ChatCompletion.Handler>();
        services.AddScoped<IValidator<ChatCompletion.Command>, ChatCompletion.Validator>();
        return services;
    }

    /// <summary>Maps the OpenAI-compatible model endpoint the agents host calls and the one that says which models are in use.</summary>
    public static IEndpointRouteBuilder MapModelGatewayEndpoints(this IEndpointRouteBuilder routes)
    {
        ChatCompletion.MapEndpoint(routes);
        GetModelsInUse.MapEndpoint(routes);
        return routes;
    }

    /// <summary>Applies the module migrations. Run after the core, Languages and Platform migrations.</summary>
    public static async Task MigrateModelGatewayAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ModelGatewayDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
