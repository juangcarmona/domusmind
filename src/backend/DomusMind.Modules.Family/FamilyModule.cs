using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Family;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Family.Persistence;
using DomusMind.Modules.Operation.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Modules.Family;

public static class FamilyModule
{
    public static IServiceCollection AddFamilyModule(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<AddMember.AddMemberCommand, AddMemberResponse>, AddMember.AddMemberCommandHandler>();
        services.AddScoped<ICommandHandler<CompleteOnboarding.CompleteOnboardingCommand, CompleteOnboardingResponse>, CompleteOnboarding.CompleteOnboardingCommandHandler>();
        services.AddScoped<ICommandHandler<ConfirmFamilyTimeZone.ConfirmFamilyTimeZoneCommand, ConfirmFamilyTimeZoneResponse>, ConfirmFamilyTimeZone.ConfirmFamilyTimeZoneHandler>();
        services.AddScoped<ICommandHandler<CreateFamily.CreateFamilyCommand, CreateFamilyResponse>, CreateFamily.CreateFamilyCommandHandler>();
        services.AddScoped<ICommandHandler<LeaveHousehold.Command, Guid?>, LeaveHousehold.Handler>();
        services.AddScoped<ICommandHandler<DisableMemberAccess.DisableMemberAccessCommand, DisableMemberAccessResponse>, DisableMemberAccess.DisableMemberAccessCommandHandler>();
        services.AddScoped<ICommandHandler<DismissRecoveryNotice.Command, bool>, DismissRecoveryNotice.Handler>();
        services.AddScoped<ICommandHandler<EnableMemberAccess.EnableMemberAccessCommand, EnableMemberAccessResponse>, EnableMemberAccess.EnableMemberAccessCommandHandler>();
        services.AddScoped<IQueryHandler<GetEnrichedTimeline.GetEnrichedTimelineQuery, EnrichedTimelineResponse>, GetEnrichedTimeline.GetEnrichedTimelineQueryHandler>();
        services.AddScoped<IQueryHandler<GetFamily.GetFamilyQuery, FamilyResponse>, GetFamily.GetFamilyQueryHandler>();
        services.AddScoped<IQueryHandler<GetFamilyMembers.GetFamilyMembersQuery, IReadOnlyCollection<MemberDirectoryItemResponse>>, GetFamilyMembers.GetFamilyMembersQueryHandler>();
        services.AddScoped<IQueryHandler<GetHouseholdTimeline.GetHouseholdTimelineQuery, HouseholdTimelineResponse>, GetHouseholdTimeline.GetHouseholdTimelineQueryHandler>();
        services.AddScoped<IQueryHandler<GetMemberActivity.GetMemberActivityQuery, MemberActivityResponse>, GetMemberActivity.GetMemberActivityQueryHandler>();
        services.AddScoped<IQueryHandler<GetMemberDetails.GetMemberDetailsQuery, MemberDetailResponse>, GetMemberDetails.GetMemberDetailsQueryHandler>();
        services.AddScoped<IQueryHandler<GetRecoveryNotices.Query, IReadOnlyList<RecoveryMessage>>, GetRecoveryNotices.Handler>();
        services.AddScoped<IQueryHandler<GetMyFamily.GetMyFamilyQuery, FamilyResponse>, GetMyFamily.GetMyFamilyQueryHandler>();
        services.AddScoped<IQueryHandler<GetWeeklyGrid.GetWeeklyGridQuery, WeeklyGridResponse>, GetWeeklyGrid.GetWeeklyGridQueryHandler>();
        services.AddScoped<ICommandHandler<InviteMember.InviteMemberCommand, InviteMemberResponse>, InviteMember.InviteMemberCommandHandler>();
        services.AddScoped<ICommandHandler<LinkMemberAccount.LinkMemberAccountCommand, LinkMemberAccountResponse>, LinkMemberAccount.LinkMemberAccountCommandHandler>();
        services.AddScoped<ICommandHandler<ManageAccessInvitation.ManageAccessInvitationCommand, AccessInvitation?>, ManageAccessInvitation.ManageAccessInvitationCommandHandler>();
        services.AddScoped<ICommandHandler<ProvisionMemberAccess.ProvisionMemberAccessCommand, ProvisionMemberAccessResponse>, ProvisionMemberAccess.ProvisionMemberAccessCommandHandler>();
        services.AddScoped<ICommandHandler<RegenerateTemporaryPassword.RegenerateTemporaryPasswordCommand, RegenerateTemporaryPasswordResponse>, RegenerateTemporaryPassword.RegenerateTemporaryPasswordCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateFamilySettings.UpdateFamilySettingsCommand, UpdateFamilySettingsResponse>, UpdateFamilySettings.UpdateFamilySettingsCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateMember.UpdateMemberCommand, UpdateMemberResponse>, UpdateMember.UpdateMemberCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateMemberProfile.UpdateMemberProfileCommand, UpdateMemberProfileResponse>, UpdateMemberProfile.UpdateMemberProfileCommandHandler>();
        services.AddScoped<IHouseholdReader, HouseholdReader>();
        services.AddScoped<IRecoveryRoster, HouseholdReader>();
        services.AddScoped<IHouseholdFileMembers, HouseholdReader>();
        services.AddScoped<IFamilyQueries, FamilyQueries>();
        services.AddScoped<IMemberAccessInvitations, MemberAccessInvitations>();
        services.AddScoped<IHouseholdManagers, HouseholdManagerReader>();
        services.AddScoped<IHomeMembers, HomeMemberDirectory>();
        services.AddScoped<IDocumentFamilyMembers, DocumentFamilyMembers>();
        services.AddScoped<IDocumentFamilyTimeZoneReader, DocumentFamilyTimeZoneReader>();
        services.AddScoped<IListTimeZoneReader, DocumentFamilyTimeZoneReader>();
        return services;
    }

    public static IServiceCollection AddFamilyPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("domusmind");
        services.AddDbContext<FamilyDbContext>(options => FamilyPersistence.Configure(options, connectionString));
        services.AddScoped<IEventLogCommitParticipant, FamilyEventCommitParticipant>();
        return services;
    }

    public static IEndpointRouteBuilder MapFamilyEndpoints(this IEndpointRouteBuilder routes)
    {
        AddMember.MapEndpoint(routes);
        CompleteOnboarding.MapEndpoint(routes);
        ConfirmFamilyTimeZone.MapEndpoint(routes);
        CreateFamily.MapEndpoint(routes);
        LeaveHousehold.MapEndpoint(routes);
        DisableMemberAccess.MapEndpoint(routes);
        EnableMemberAccess.MapEndpoint(routes);
        GetEnrichedTimeline.MapEndpoint(routes);
        GetFamily.MapEndpoint(routes);
        GetFamilyMembers.MapEndpoint(routes);
        GetHouseholdTimeline.MapEndpoint(routes);
        GetMemberActivity.MapEndpoint(routes);
        GetMemberDetails.MapEndpoint(routes);
        GetMyFamily.MapEndpoint(routes);
        GetWeeklyGrid.MapEndpoint(routes);
        InviteMember.MapEndpoint(routes);
        LinkMemberAccount.MapEndpoint(routes);
        // Recovery is available only in the sign-in mode selected at startup.
        var oidc = routes.ServiceProvider.GetRequiredService<IConfiguration>()["Authentication:Mode"] == "oidc-bff";
        var recovery = routes.MapGroup("").AddEndpointFilter(async (context, next) =>
        {
            if (!oidc) return Results.NotFound();
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            return await next(context);
        });
        ManageAccessInvitation.MapEndpoint(recovery);
        GetRecoveryNotices.MapEndpoint(recovery);
        DismissRecoveryNotice.MapEndpoint(recovery);
        ProvisionMemberAccess.MapEndpoint(routes);
        RegenerateTemporaryPassword.MapEndpoint(routes);
        UpdateFamilySettings.MapEndpoint(routes);
        UpdateMember.MapEndpoint(routes);
        UpdateMemberProfile.MapEndpoint(routes);
        return routes;
    }

    public static async Task MigrateFamilyAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
