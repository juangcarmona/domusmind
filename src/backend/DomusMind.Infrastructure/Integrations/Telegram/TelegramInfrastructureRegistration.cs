using DomusMind.Application.Abstractions.Integrations.Telegram;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public static class TelegramInfrastructureRegistration
{
    public static IServiceCollection AddTelegramInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<TelegramOptions>(config.GetSection("Telegram"));
        services.AddHttpClient<TelegramBotApi>(client => { client.Timeout = TimeSpan.FromSeconds(35); client.MaxResponseContentBufferSize = 2 * 1024 * 1024; })
            .RemoveAllLoggers().ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.AddScoped<ITelegramPairingInvalidator, TelegramPairingInvalidator>();
        services.AddScoped<ITelegramBotApi>(p => p.GetRequiredService<TelegramBotApi>());
        services.AddScoped<ITelegramUpdates>(p => p.GetRequiredService<TelegramBotApi>());
        services.AddScoped<TelegramStreamStore>();
        services.AddScoped<ITelegramStreamEvidence>(p => p.GetRequiredService<TelegramStreamStore>());
        services.AddScoped<TelegramUpdateProcessor>();
        services.AddSingleton<ITelegramTransientBodies, TelegramTransientBodies>();
        services.AddHostedService<BackgroundJobs.Telegram.TelegramIngressWorker>();
        services.AddHostedService<BackgroundJobs.Telegram.TelegramIdentityRetentionWorker>();
        return services;
    }
}
