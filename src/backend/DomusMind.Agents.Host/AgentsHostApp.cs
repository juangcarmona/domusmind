using DomusMind.Agents.Host.Core;
using DomusMind.Agents.Host.Persistence;
using DomusMind.Agents.Host.Running;
using DomusMind.Agents.Host.Skills;
using DomusMind.ServiceDefaults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using OpenTelemetry.Trace;

namespace DomusMind.Agents.Host;

/// <summary>Composition of the agents host: a worker that pulls work from the core, plus the health endpoints.</summary>
public static class AgentsHostApp
{
    public const string SourceName = "DomusMind.Agents.Host";

    public static WebApplication Create(string[] args, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ApplicationName = SourceName });
        builder.AddServiceDefaults();
        builder.Services.ConfigureOpenTelemetryTracerProvider(tracing => tracing.AddSource(SourceName));
        builder.Services.Configure<AgentsHostOptions>(builder.Configuration.GetSection(AgentsHostOptions.Section));
        builder.Services.Configure<CoreConnectionOptions>(builder.Configuration.GetSection(CoreConnectionOptions.Section));

        builder.Services.AddHttpClient(CoreClient.HttpClientName, (services, client) =>
        {
            var core = services.GetRequiredService<IOptions<CoreConnectionOptions>>().Value;
            client.BaseAddress = new Uri(core.BaseUrl.TrimEnd('/') + "/");
            client.Timeout = Timeout.InfiniteTimeSpan;
            if (Uri.TryCreate(core.Origin, UriKind.Absolute, out var origin))
            {
                client.DefaultRequestHeaders.Add("X-Forwarded-Proto", origin.Scheme);
                client.DefaultRequestHeaders.Add("X-Forwarded-Host", origin.Authority);
            }
        });
        builder.Services.AddSingleton<CoreClient>();
        builder.Services.TryAddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<SkillStore>();
        builder.Services.AddSingleton<SkillSeeder>();
        builder.Services.AddSingleton<SkillCaseLoader>();
        // No verifier model is wired in production yet (recorded gap): proposals stay unverified and nothing activates.
        builder.Services.AddSingleton<IVerifierModel, UnavailableVerifierModel>();
        builder.Services.AddSingleton<SkillVerifier>();
        builder.Services.AddSingleton<ISkillNotices, CoreSkillNotices>();
        builder.Services.AddSingleton<SkillWork>();
        builder.Services.AddSingleton<SkillWorkRunner>();
        builder.Services.AddSingleton<AgentRunner>();
        builder.Services.AddDbContext<AgentsDbContext>(db => db.UseNpgsql(
            builder.Configuration.GetConnectionString("agents"),
            npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory")));
        builder.Services.AddHostedService<AgentsWorker>();
        configure?.Invoke(builder);

        var app = builder.Build();
        app.MapDefaultEndpoints();
        return app;
    }
}
