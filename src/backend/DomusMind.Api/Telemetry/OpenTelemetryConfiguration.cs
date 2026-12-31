using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace DomusMind.Api.Telemetry;

internal static class OpenTelemetryConfiguration
{
    public static void AddApplicationTelemetry(this WebApplicationBuilder builder)
    {
        if (string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
        {
            return;
        }

        builder.Logging.AddFilter("System.Net.Http", LogLevel.None);
        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddAttributes(new Dictionary<string, object>
            {
                ["service.name"] = "domusmind.api",
                ["service.namespace"] = "domusmind",
                ["service.version"] = builder.Configuration["DOMUSMIND_VERSION"] ?? "unknown",
                ["deployment.environment.name"] = builder.Environment.EnvironmentName.ToLowerInvariant(),
            }))
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation())
            .WithTracing(tracing => tracing
                .SetSampler(new ParentBasedSampler(new AlwaysOnSampler()))
                .AddSource("Npgsql")
                .AddProcessor(new TelemetryPrivacyProcessor())
                .AddAspNetCoreInstrumentation(options =>
                    options.EnrichWithHttpRequest = static (activity, _) =>
                    {
                        activity.SetTag("url.path", null);
                        activity.SetTag("url.query", null);
                        activity.SetTag("http.target", null);
                    })
                .AddHttpClientInstrumentation(options =>
                {
                    // Bot API credentials are part of the URL; never collect these spans.
                    options.FilterHttpRequestMessage = static request => !string.Equals(
                        request.RequestUri?.Host, "api.telegram.org", StringComparison.OrdinalIgnoreCase);
                    options.EnrichWithHttpRequestMessage = static (activity, request) =>
                    {
                        activity.DisplayName = $"HTTP {request.Method.Method} {request.RequestUri?.Host ?? "outbound"}";
                        activity.SetTag("url.full", null);
                        activity.SetTag("url.path", null);
                        activity.SetTag("url.query", null);
                        activity.SetTag("http.url", null);
                        activity.SetTag("http.target", null);
                    };
                }));

        builder.Services.AddOpenTelemetry().UseOtlpExporter();
    }
}
