using DomusMind.Application.Abstractions.Integrations.Herd;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Integrations.Herd;

public static class HerdDocumentAnswersRegistration
{
    public static IServiceCollection AddHerdDocumentAnswers(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(HerdDocumentAnswersOptions.SectionName);
        if (!section.GetValue<bool>(nameof(HerdDocumentAnswersOptions.Enabled))) return services;

        services.AddOptions<HerdDocumentAnswersOptions>().Bind(section);
        services.TryAddSingleton(TimeProvider.System);
        services.AddHttpClient(HerdDocumentAnswersClient.HttpClientName, client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
            client.MaxResponseContentBufferSize = HerdDocumentAnswersClient.MaxResponseBytes;
        }).RemoveAllLoggers().ConfigurePrimaryHttpMessageHandler(provider =>
        {
            var options = provider.GetRequiredService<IOptions<HerdDocumentAnswersOptions>>().Value;
            return HerdFamilyTlsHandler.Create(options.TrustCertificateFile, options.ClientCertificateFile, options.ClientPrivateKeyFile);
        });
        services.AddSingleton<IHerdDocumentAnswersClient, HerdDocumentAnswersClient>();
        return services;
    }
}
