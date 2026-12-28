using DomusMind.Modules.Platform.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Application.Features.Chats.Telegram;

public static class TelegramApplicationRegistration
{
    public static void AddNativeTelegramPlanning(this IServiceCollection services)
    {
        services.AddScoped<ITelegramFamilyActionPlanner, NativeTelegramFamilyActionPlanner>();
        services.AddScoped<ITelegramPlanningAuthority, TelegramPlanningAuthority>();
        services.AddScoped<TelegramHomeInterpreter>();
    }

    public static IServiceCollection AddTelegramApplication(this IServiceCollection services)
    {
        services.AddScoped<TelegramAccess>();
        services.AddScoped<TelegramAudiencePolicy>();
        services.AddScoped<TelegramInvocationAdmission>();
        services.AddScoped<TelegramHelp>();
        services.AddScoped<TelegramShoppingAuthority>();
        services.AddScoped<ICommandHandler<SetTelegramShoppingConsentCommand, TelegramMutationResult>, SetTelegramShoppingConsentHandler>();
        services.AddScoped<ICommandHandler<SetTelegramDocumentAnswerConsentCommand, TelegramMutationResult>, SetTelegramDocumentAnswerConsentHandler>();
        services.AddScoped<TelegramIdentityObservationPolicy>();
        services.AddScoped<TelegramReadDisclosurePolicy>();
        services.AddScoped<TelegramReadResources>();
        services.AddScoped<TelegramResourceOptions>();
        services.AddScoped<IQueryHandler<GetTelegramSetupQuery, TelegramSetupInfo>, GetTelegramSetupHandler>();
        services.AddScoped<TelegramReadAuthority>();
        services.AddScoped<TelegramAudienceContext>();
        services.AddScoped<TelegramAnswerProducer>();
        services.AddScoped<TelegramHerdSpecialist>();
        services.AddScoped<TelegramPublicationPolicy>();
        services.AddScoped<TelegramPublicationConfiguration>();
        services.AddScoped<TelegramSharedAgenda>();
        services.AddScoped<TelegramLegacyAgendaTransition>();
        services.AddScoped<ICommandHandler<ReplaceTelegramAgendaPublicationCommand, TelegramMutationResult>, SaveTelegramSharedAgendaHandler>();
        services.AddScoped<IQueryHandler<GetTelegramSharedAgendaQuery, TelegramSharedAgendaSettings>, GetTelegramSharedAgendaHandler>();
        services.AddScoped<ICommandHandler<SaveTelegramSharedAgendaCommand, TelegramMutationResult>, SaveTelegramSharedAgendaHandler>();
        services.AddScoped<ICommandHandler<RevokeTelegramSharedAgendaCommand, TelegramMutationResult>, RevokeTelegramSharedAgendaHandler>();
        services.AddScoped<TelegramDailyAgendaProducer>();
        services.AddScoped<IQueryHandler<GetTelegramPublicationsQuery, TelegramPublicationsResponse>, GetTelegramPublicationsHandler>();
        services.AddScoped<ICommandHandler<CreateTelegramPublicationCommand, TelegramMutationResult>, CreateTelegramPublicationHandler>();
        services.AddScoped<ICommandHandler<UpdateTelegramPublicationCommand, TelegramMutationResult>, UpdateTelegramPublicationHandler>();
        services.AddScoped<ICommandHandler<EnableTelegramPublicationCommand, TelegramMutationResult>, EnableTelegramPublicationHandler>();
        services.AddScoped<ICommandHandler<PauseTelegramPublicationCommand, TelegramMutationResult>, PauseTelegramPublicationHandler>();
        services.AddScoped<ICommandHandler<RevokeTelegramPublicationCommand, TelegramMutationResult>, RevokeTelegramPublicationHandler>();
        services.AddScoped<ICommandHandler<CreateTelegramReadGrantCommand, TelegramMutationResult>, CreateTelegramReadGrantHandler>();
        services.AddScoped<ICommandHandler<RevokeTelegramReadGrantCommand, TelegramMutationResult>, RevokeTelegramReadGrantHandler>();
        services.AddScoped<IQueryHandler<GetTelegramReadSettingsQuery, TelegramReadSettings>, GetTelegramReadSettingsHandler>();
        services.AddScoped<ICommandHandler<PairTelegramGroupCommand, TelegramMutationResult>, PairTelegramGroupHandler>();
        services.AddScoped<ICommandHandler<DisconnectTelegramGroupCommand, TelegramMutationResult>, DisconnectTelegramGroupHandler>();
        services.AddScoped<ICommandHandler<AttestTelegramAudienceCommand, TelegramMutationResult>, AttestTelegramAudienceHandler>();
        services.AddScoped<ICommandHandler<BeginTelegramIdentityCommand, TelegramChallengeIssued>, BeginTelegramIdentityHandler>();
        services.AddScoped<ICommandHandler<ConfirmTelegramIdentityCommand, TelegramMutationResult>, ConfirmTelegramIdentityHandler>();
        services.AddScoped<ICommandHandler<RevokeTelegramIdentityCommand, TelegramMutationResult>, RevokeTelegramIdentityHandler>();
        services.AddScoped<ICommandHandler<ObserveTelegramIdentityCommand, bool>, ObserveTelegramIdentityHandler>();
        services.AddScoped<IQueryHandler<GetTelegramIntegrationQuery, TelegramIntegrationStatus>, GetTelegramIntegrationHandler>();
        return services;
    }
}
