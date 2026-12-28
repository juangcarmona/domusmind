using System.Diagnostics;
using DomusMind.Api.Telemetry;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace DomusMind.Api.Tests.Telemetry;

public sealed class ApplicationTelemetryTests
{
    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task ConfiguredEndpointEnablesTelemetryWithoutChangingEnvironment(string environment)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = environment,
        });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["OTEL_EXPORTER_OTLP_ENDPOINT"] = "http://127.0.0.1:14318",
        });

        builder.AddApplicationTelemetry();
        await using var application = builder.Build();

        application.Environment.EnvironmentName.Should().Be(environment);
        application.Services.GetService<TracerProvider>().Should().NotBeNull();
        application.Services.GetService<MeterProvider>().Should().NotBeNull();
    }

    [Fact]
    public async Task MissingEndpointDoesNotInstallExportProviders()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["OTEL_EXPORTER_OTLP_ENDPOINT"] = "",
        });
        builder.AddApplicationTelemetry();
        await using var application = builder.Build();
        application.Services.GetService<TracerProvider>().Should().BeNull();
        application.Services.GetService<MeterProvider>().Should().BeNull();
    }

    [Fact]
    public void HttpSpanKeepsRouteAndCorrelationButDropsContentAndCredentials()
    {
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "DomusMind.TelemetryPrivacy.Tests",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
        };
        ActivitySource.AddActivityListener(listener);
        using var source = new ActivitySource("DomusMind.TelemetryPrivacy.Tests");
        using var activity = source.StartActivity("GET /household/private-value?token=secret", ActivityKind.Server)!
            .SetTag("http.request.method", "GET")
            .SetTag("http.route", "/family/{id}")
            .SetTag("http.request.header.authorization", "Bearer private")
            .SetTag("url.full", "https://example.test/family/private?token=secret")
            .SetTag("herd.execution.id", "exec-technical-001")
            .SetTag("family.name", "private")
            .SetStatus(ActivityStatusCode.Error, "private exception message");
        var traceId = activity.TraceId;
        new TelemetryPrivacyProcessor().OnEnd(activity);
        activity.TagObjects.Should().OnlyContain(tag => new[] { "http.request.method", "http.route", "herd.execution.id" }.Contains(tag.Key));
        activity.TraceId.Should().Be(traceId);
        activity.Status.Should().Be(ActivityStatusCode.Error);
        activity.StatusDescription.Should().BeNullOrEmpty();
        activity.DisplayName.Should().NotContain("private");
    }
}
