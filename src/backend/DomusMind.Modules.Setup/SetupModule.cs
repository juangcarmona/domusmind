using Microsoft.Extensions.Configuration;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Setup.Contracts;
using DomusMind.Modules.Setup.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
namespace DomusMind.Modules.Setup;
public static class SetupModule
{
    public static IServiceCollection AddSetupModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IQueryHandler<GetSetupStatusQuery, SetupStatusResponse>, GetSetupStatusQueryHandler>();
        services.AddScoped<ICommandHandler<InitializeSystemCommand, InitializeSystemResponse>, InitializeSystemCommandHandler>();
        services.AddDbContext<SetupDbContext>(options => options.UseNpgsql(
            configuration.GetConnectionString("domusmind"), x => x.MigrationsHistoryTable("__EFMigrationsHistory", "setup")));
        services.AddScoped<ISystemInitializationState, SystemInitializationRepository>();
        return services;
    }
    public static IEndpointRouteBuilder MapSetupEndpoints(this IEndpointRouteBuilder routes)
    {
        GetSetupStatusEndpoint.Map(routes);
        InitializeSystemEndpoint.Map(routes);
        return routes;
    }
    public static async Task MigrateSetupAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<SetupDbContext>().Database.MigrateAsync(cancellationToken);
    }
}
