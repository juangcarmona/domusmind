using DomusMind.Application.Features.Chats.Telegram;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Integrations.Herd;

public sealed class HerdFamilyIntentOptions
{
    public const string SectionName = "HerdFamilyIntent";
    public const string Route = "/family/v1/plan-intent";

    public bool Enabled { get; set; }
    public bool EnableOwlContext { get; set; }
    public string Endpoint { get; set; } = "";
    public string TrustCertificateFile { get; set; } = "";
    public string ClientCertificateFile { get; set; } = "";
    public string ClientPrivateKeyFile { get; set; } = "";

    internal Uri? GetEndpoint() =>
        Enabled && Uri.TryCreate(Endpoint, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
        && uri.AbsolutePath == Route && uri.UserInfo.Length == 0 && uri.Query.Length == 0 && uri.Fragment.Length == 0 ? uri : null;
}

public static class HerdFamilyIntentRegistration
{
    public static IServiceCollection AddHerdFamilyIntent(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(HerdFamilyIntentOptions.SectionName);
        if (!section.GetValue<bool>(nameof(HerdFamilyIntentOptions.Enabled))) return services;

        services.AddOptions<HerdFamilyIntentOptions>().Bind(section);
        services.TryAddSingleton(TimeProvider.System);
        services.AddHttpClient(HerdFamilyIntentOptions.SectionName, client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
            client.MaxResponseContentBufferSize = HerdFamilyIntentPlanner.MaxResponseBytes;
        }).RemoveAllLoggers().ConfigurePrimaryHttpMessageHandler(provider =>
        {
            var options = provider.GetRequiredService<IOptions<HerdFamilyIntentOptions>>().Value;
            return HerdFamilyTlsHandler.Create(options.TrustCertificateFile, options.ClientCertificateFile, options.ClientPrivateKeyFile);
        });
        services.AddSingleton<ITelegramFamilyActionPlanner, HerdFamilyIntentPlanner>();
        if (section.GetValue<bool>(nameof(HerdFamilyIntentOptions.EnableOwlContext)))
            services.AddSingleton<ITelegramOwlCoordinator, HerdOwlCoordinator>();
        return services;
    }
}
