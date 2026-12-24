using DomusMind.ServiceDefaults;

namespace DomusMind.Agents.Host;

/// <summary>Composition of the agents host: a worker that pulls work from the core, plus the health endpoints.</summary>
public static class AgentsHostApp
{
    public const string SourceName = "DomusMind.Agents.Host";

    public static WebApplication Create(string[] args, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ApplicationName = SourceName });
        builder.AddServiceDefaults();
        builder.Services.Configure<AgentsHostOptions>(builder.Configuration.GetSection(AgentsHostOptions.Section));
        builder.Services.Configure<CoreConnectionOptions>(builder.Configuration.GetSection(CoreConnectionOptions.Section));
        builder.Services.AddHostedService<AgentsWorker>();
        configure?.Invoke(builder);

        var app = builder.Build();
        app.MapDefaultEndpoints();
        return app;
    }
}
