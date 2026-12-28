using DomusMind.Application.Abstractions.Integrations.Herd;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Integrations.Herd;

public static class HerdFamilySynthesisRegistration
{
    public static IServiceCollection AddHerdFamilySynthesis(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(HerdFamilySynthesisOptions.SectionName);
        if (!section.GetValue<bool>(nameof(HerdFamilySynthesisOptions.Enabled))) return services;

        services.AddOptions<HerdFamilySynthesisOptions>().Bind(section);
        services.TryAddSingleton(TimeProvider.System);
        services.AddHttpClient(HerdFamilySynthesisClient.HttpClientName, client =>
        {
            client.Timeout = TimeSpan.FromSeconds(25);
            client.MaxResponseContentBufferSize = 32 * 1024;
        }).RemoveAllLoggers().ConfigurePrimaryHttpMessageHandler(provider =>
            HerdFamilyTlsHandler.Create(provider.GetRequiredService<IOptions<HerdFamilySynthesisOptions>>().Value));
        services.AddSingleton<IHerdFamilySynthesisClient, HerdFamilySynthesisClient>();
        return services;
    }
}
