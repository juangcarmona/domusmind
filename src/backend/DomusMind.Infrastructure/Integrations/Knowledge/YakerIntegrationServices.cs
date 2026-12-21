using DomusMind.Application.Abstractions.Integrations.Knowledge;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DomusMind.Infrastructure.Integrations.Knowledge;

public static class YakerIntegrationServices
{
    public static IServiceCollection AddYakerIntegration(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(YakerOptions.SectionName);
        services.AddOptions<YakerOptions>().Bind(section)
            .Validate(options => options.IsValid(), "Yaker requires valid endpoints, a domain and distinct service credentials.")
            .ValidateOnStart();
        if (!section.GetValue<bool>(nameof(YakerOptions.Enabled)))
            return services;

        services.TryAddSingleton(TimeProvider.System);
        services.AddHttpClient(YakerTokenProvider.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(10))
            .RemoveAllLoggers()
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
        services.AddHttpClient(YakerClient.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(30))
            .RemoveAllLoggers()
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
        services.AddSingleton<YakerTokenProvider>();
        services.AddSingleton<IYakerClient, YakerClient>();
        return services;
    }
}
