using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Languages.Contracts;
using DomusMind.Modules.Languages.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Languages;

/// <summary>Composition entry point of the Languages module (ADR-0023): the only public entry point of the implementation assembly (the EF migration is public only because EF requires it).</summary>
public static class LanguagesModule
{
    public static IServiceCollection AddLanguagesModule(this IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<GetSupportedLanguages.Query, SupportedLanguagesResponse>, GetSupportedLanguages.Handler>();
        return services;
    }

    /// <summary>Registers the module DbContext (schema "languages") and the reader behind <see cref="ISupportedLanguageReader"/>.</summary>
    public static IServiceCollection AddLanguagesPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("domusmind");
        services.AddDbContext<LanguagesDbContext>(options => LanguagesPersistence.Configure(options, connectionString));
        services.TryAddScoped<ISupportedLanguageReader, SupportedLanguageReader>();
        return services;
    }

    public static IEndpointRouteBuilder MapLanguagesEndpoints(this IEndpointRouteBuilder routes)
    {
        GetSupportedLanguages.MapEndpoint(routes);
        return routes;
    }

    /// <summary>Applies the module migrations. Run after the core migrations (the move migration needs the core table first).</summary>
    public static async Task MigrateLanguagesAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LanguagesDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }

    /// <summary>Seeds the default languages when the table is empty. Run after <see cref="MigrateLanguagesAsync"/>.</summary>
    public static Task SeedLanguagesAsync(IServiceProvider services, CancellationToken cancellationToken) =>
        LanguageSeedService.SeedAsync(services, cancellationToken);
}
