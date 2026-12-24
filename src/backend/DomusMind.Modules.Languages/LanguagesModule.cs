using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Languages.Contracts;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Modules.Languages;

/// <summary>Composition entry point of the Languages module (ADR-0023): the only public type of the implementation assembly.</summary>
public static class LanguagesModule
{
    public static IServiceCollection AddLanguagesModule(this IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<GetSupportedLanguages.Query, SupportedLanguagesResponse>, GetSupportedLanguages.Handler>();
        return services;
    }

    public static IEndpointRouteBuilder MapLanguagesEndpoints(this IEndpointRouteBuilder routes)
    {
        GetSupportedLanguages.MapEndpoint(routes);
        return routes;
    }
}
