using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Application.Features.Chats.Telegram;

public static class TelegramApplicationRegistration
{
    public static IServiceCollection AddTelegramApplication(this IServiceCollection services)
    {
        services.AddScoped<TelegramAccess>();
        services.AddScoped<TelegramAudiencePolicy>();
        services.AddScoped<TelegramInvocationAdmission>();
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
