using DomusMind.Application.Abstractions.Integrations.Telegram;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public static class TelegramInfrastructureRegistration
{
    public static IServiceCollection AddTelegramInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<TelegramOptions>(config.GetSection("Telegram"));
        services.AddHttpClient<ITelegramBotApi, TelegramBotApi>(client => client.Timeout = TimeSpan.FromSeconds(35))
            .RemoveAllLoggers().ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.AddScoped<ITelegramPairingInvalidator, TelegramPairingInvalidator>();
        services.AddSingleton<ITelegramStreamEvidence, UnavailableTelegramStreamEvidence>();
        services.AddHostedService<BackgroundJobs.Telegram.TelegramIdentityRetentionWorker>();
        return services;
    }
}

// Replaced by the persisted polling evidence in #396. Missing ingress cannot prove an audience.
public sealed class UnavailableTelegramStreamEvidence : ITelegramStreamEvidence
{
    public Task<TelegramStreamEvidence> ReadAsync(long botId, CancellationToken ct)
        => Task.FromResult(new TelegramStreamEvidence(false, 0));
}
