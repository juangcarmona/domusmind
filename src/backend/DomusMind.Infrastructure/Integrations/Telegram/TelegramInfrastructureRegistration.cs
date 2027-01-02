using DomusMind.Modules.Platform.Contracts;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public static class TelegramInfrastructureRegistration
{
    public static IEndpointRouteBuilder MapTelegramEndpoints(this IEndpointRouteBuilder routes)
    {
        TelegramGroupAssistance.MapEndpoints(routes);
        TelegramHistoryEndpoints.Map(routes);
        RetryTelegramSummary.MapEndpoint(routes);
        return routes;
    }

    internal static IServiceCollection AddTelegramGroupSettings(this IServiceCollection services)
    {
        services.AddScoped<TelegramMemberHistory>();
        services.AddScoped<ICommandHandler<DisconnectTelegramGroupCommand, TelegramMutationResult>, DisconnectTelegramGroupHandler>();
        services.AddScoped<ICommandHandler<AttestTelegramAudienceCommand, TelegramMutationResult>, AttestTelegramAudienceHandler>();
        services.AddScoped<IQueryHandler<TelegramGroupAssistance.Query, TelegramAssistance>, TelegramGroupAssistance.QueryHandler>();
        services.AddScoped<ICommandHandler<TelegramGroupAssistance.Command, TelegramMutationResult>, TelegramGroupAssistance.CommandHandler>();
        services.AddScoped<IQueryHandler<GetTelegramSharedAgendaQuery, TelegramSharedAgendaSettings>, GetTelegramSharedAgendaHandler>();
        services.AddScoped<ICommandHandler<RetryTelegramSummary.Command, TelegramMutationResult>, RetryTelegramSummary.Handler>();
        return services;
    }

    public static IServiceCollection AddTelegramInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<TelegramOptions>(config.GetSection("Telegram"));
        services.AddHttpClient<TelegramBotApi>(client => { client.Timeout = TimeSpan.FromSeconds(35); client.MaxResponseContentBufferSize = 2 * 1024 * 1024; })
            .RemoveAllLoggers().ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.AddScoped<TelegramAudienceContext>();
        services.AddScoped<TelegramDailyAgendaProducer>();
        services.AddScoped<TelegramRecurringAgendaAudience>();
        services.AddScoped<IRecurringAgendaAudience>(sp => sp.GetRequiredService<TelegramRecurringAgendaAudience>());
        services.AddScoped<IRecurringAgendaPublication>(sp => sp.GetRequiredService<TelegramRecurringAgendaAudience>());
        services.AddScoped<IPublicationChannel, TelegramAgendaAssignmentChannel>();
        services.AddScoped<TelegramAssignmentConversation>();
        services.AddTelegramGroupSettings();
        services.AddScoped<ITelegramPairingInvalidator, TelegramPairingInvalidator>();
        services.AddScoped<ITelegramBotApi>(p => p.GetRequiredService<TelegramBotApi>());
        services.AddSingleton<TelegramProcessIdentity>();
        services.AddSingleton<TelegramSendPacer>();
        services.AddScoped<ITelegramDocumentFiles>(p => p.GetRequiredService<TelegramBotApi>());
        services.AddScoped<ITelegramMessages>(p => p.GetRequiredService<TelegramBotApi>());
        services.AddScoped<ITelegramUpdates>(p => p.GetRequiredService<TelegramBotApi>());
        services.AddScoped<ITelegramPublicLinks, TelegramPublicLinks>();
        services.AddSingleton<ITelegramSetupHints, TelegramSetupHints>();
        services.AddScoped<TelegramStreamStore>();
        services.AddScoped<ITelegramAgendaSettingsFence, TelegramAgendaSettingsFence>();
        services.AddScoped<TelegramReceiverRecovery>();
        services.AddScoped<ITelegramStreamEvidence>(p => p.GetRequiredService<TelegramStreamStore>());
        services.AddScoped<TelegramConversationMemory>();
        services.AddScoped<TelegramUpdateProcessor>();
        services.AddScoped<ITelegramDocumentImportFence, TelegramDocumentImportFence>();
        services.AddScoped<TelegramDocumentImports>();
        services.AddScoped<TelegramDocumentImportDelivery>();
        services.AddScoped<TelegramFamilyActionPlanning>();
        services.AddScoped<IChatPlanNotices, ChatPlanNotices>();
        if (config.GetValue<bool>("Telegram:ShoppingConfirmationEnabled"))
            services.AddScoped<ITelegramShoppingActions, TelegramShoppingActions>();
        services.AddScoped<TelegramExecutionFinalizer>();
        services.AddScoped<ITelegramPlanningAuthority, TelegramPlanningAuthority>();
        services.AddScoped<TelegramConversationTools>();
        services.AddScoped<ITelegramConversationTools>(sp => sp.GetRequiredService<TelegramConversationTools>());
        services.AddScoped<TelegramConversationAnswer>();
        services.AddScoped<TelegramAnswerExecution>();
        if (config.GetValue<bool>("Telegram:DocumentGroupSearchEnabled"))
            services.AddScoped<TelegramGroupDocumentAnswers>();
        services.AddScoped<TelegramSummaryNotices>();
        services.AddScoped<TelegramPublicationScheduler>();
        services.AddHostedService<BackgroundJobs.Telegram.TelegramPublicationWorker>();
        services.AddScoped<TelegramReminders>();
        services.AddHostedService<BackgroundJobs.Telegram.TelegramReminderWorker>();
        services.AddScoped<TelegramResultDelivery>();
        services.AddScoped<TelegramKeyboardRetirement>();
        services.AddHostedService<BackgroundJobs.Telegram.TelegramAnswerWorker>();
        services.AddSingleton<ITelegramTransientBodies, TelegramTransientBodies>();
        services.AddHostedService<BackgroundJobs.Telegram.TelegramIngressWorker>();
        services.AddHostedService<BackgroundJobs.Telegram.TelegramIdentityRetentionWorker>();
        return services;
    }
}
