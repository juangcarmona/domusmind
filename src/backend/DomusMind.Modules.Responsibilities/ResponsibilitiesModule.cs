using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Responsibilities;
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Modules.Responsibilities.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Modules.Responsibilities;

public static class ResponsibilitiesModule
{
    public static IServiceCollection AddResponsibilitiesHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<CreateResponsibilityDomain.Command, CreateResponsibilityDomainResponse>, CreateResponsibilityDomain.Handler>();
        services.AddScoped<ICommandHandler<AssignPrimaryOwner.Command, AssignPrimaryOwnerResponse>, AssignPrimaryOwner.Handler>();
        services.AddScoped<ICommandHandler<AssignSecondaryOwner.Command, AssignSecondaryOwnerResponse>, AssignSecondaryOwner.Handler>();
        services.AddScoped<ICommandHandler<RemoveSecondaryOwner.Command, RemoveSecondaryOwnerResponse>, RemoveSecondaryOwner.Handler>();
        services.AddScoped<ICommandHandler<TransferResponsibility.Command, TransferResponsibilityResponse>, TransferResponsibility.Handler>();
        services.AddScoped<ICommandHandler<RenameResponsibilityDomain.Command, RenameResponsibilityDomainResponse>, RenameResponsibilityDomain.Handler>();
        services.AddScoped<ICommandHandler<UpdateResponsibilityDomainColor.Command, UpdateResponsibilityDomainColorResponse>, UpdateResponsibilityDomainColor.Handler>();
        services.AddScoped<ICommandHandler<ArchiveResponsibilityDomain.Command, ArchiveResponsibilityDomainResponse>, ArchiveResponsibilityDomain.Handler>();
        services.AddScoped<ICommandHandler<RestoreResponsibilityDomain.Command, RestoreResponsibilityDomainResponse>, RestoreResponsibilityDomain.Handler>();
        services.AddScoped<IQueryHandler<GetHouseholdAreas.Query, HouseholdAreasResponse>, GetHouseholdAreas.Handler>();
        services.AddScoped<IQueryHandler<GetResponsibilityBalance.Query, ResponsibilityBalanceResponse>, GetResponsibilityBalance.Handler>();
        services.AddScoped<IQueryHandler<DetectResponsibilityOverload.Query, ResponsibilityOverloadResponse>, DetectResponsibilityOverload.Handler>();
        services.AddScoped<IQueryHandler<GetResponsibilityVisibility.Query, ResponsibilityVisibilityResponse>, GetResponsibilityVisibility.Handler>();
        services.AddScoped<IQueryHandler<SuggestResponsibilityOwner.Query, SuggestResponsibilityOwnerResponse>, SuggestResponsibilityOwner.Handler>();
        services.AddScoped<IResponsibilityAreaReader, ResponsibilityAreaReader>();
        services.AddScoped<IHouseholdResponsibilityReader, HouseholdResponsibilityReader>();
        return services;
    }

    public static IEndpointRouteBuilder MapResponsibilitiesEndpoints(this IEndpointRouteBuilder routes)
    {
        CreateResponsibilityDomain.MapEndpoint(routes);
        AssignPrimaryOwner.MapEndpoint(routes);
        AssignSecondaryOwner.MapEndpoint(routes);
        RemoveSecondaryOwner.MapEndpoint(routes);
        TransferResponsibility.MapEndpoint(routes);
        RenameResponsibilityDomain.MapEndpoint(routes);
        UpdateResponsibilityDomainColor.MapEndpoint(routes);
        ArchiveResponsibilityDomain.MapEndpoint(routes);
        RestoreResponsibilityDomain.MapEndpoint(routes);
        GetHouseholdAreas.MapEndpoint(routes);
        GetResponsibilityBalance.MapEndpoint(routes);
        DetectResponsibilityOverload.MapEndpoint(routes);
        GetResponsibilityVisibility.MapEndpoint(routes);
        SuggestResponsibilityOwner.MapEndpoint(routes);
        return routes;
    }

    public static IServiceCollection AddResponsibilitiesPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("domusmind");
        services.AddDbContext<ResponsibilitiesDbContext>(options => ResponsibilitiesPersistence.Configure(options, connectionString));
        services.AddScoped<IEventLogCommitParticipant, ResponsibilitiesEventCommitParticipant>();
        return services;
    }

    public static async Task MigrateResponsibilitiesAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ResponsibilitiesDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
