using DomusMind.Application.Features.Documents;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Integrations.Herd;

public static class HerdDocumentSynopsisRegistration
{
    public static void AddHerdDocumentSynopsis(this IServiceCollection services, IConfiguration configuration)
    {
        if (!configuration.GetValue<bool>("HerdDocumentSynopsis:Enabled")) return;
        services.AddOptions<HerdDocumentSynopsisOptions>().Bind(configuration.GetSection("HerdDocumentSynopsis"));
        services.AddHttpClient(HerdDocumentSynopsisClient.HttpClientName, client =>
        {
            client.Timeout = TimeSpan.FromSeconds(50);
            client.MaxResponseContentBufferSize = 8192;
        }).RemoveAllLoggers().ConfigurePrimaryHttpMessageHandler(provider =>
        {
            var options = provider.GetRequiredService<IOptions<HerdDocumentSynopsisOptions>>().Value;
            return HerdFamilyTlsHandler.Create(options.TrustCertificateFile, options.ClientCertificateFile, options.ClientPrivateKeyFile);
        });
        services.AddSingleton<IDocumentSynopsisGenerator, HerdDocumentSynopsisClient>();
    }
}
