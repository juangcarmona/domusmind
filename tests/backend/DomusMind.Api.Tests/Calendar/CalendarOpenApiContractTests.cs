using System.Net;
using DomusMind.Api.Tests.Platform;
using DomusMind.Modules.Calendar;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.Swagger;

namespace DomusMind.Api.Tests.Calendar;

public sealed class CalendarOpenApiContractTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private const string Connections = "/api/families/{familyId}/members/{memberId}/external-calendar-connections";

    [Fact]
    public async Task Public_calendar_paths_and_verbs_are_unchanged_by_the_module_move()
    {
        await using var host = await AgentApiHost.StartAsync(database,
            configureApp: app => { app.MapCalendarEndpoints(); return Task.CompletedTask; });
        var swagger = host.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");

        var operations = swagger.Paths
            .Where(pair => pair.Key.StartsWith("/api/events", StringComparison.Ordinal)
                || pair.Key.StartsWith("/api/calendar", StringComparison.Ordinal)
                || pair.Key.StartsWith("/calendar", StringComparison.Ordinal)
                || pair.Key.Contains("/agenda", StringComparison.Ordinal)
                || pair.Key.Contains("external-calendar", StringComparison.Ordinal))
            .SelectMany(pair => pair.Value.Operations.Keys.Select(verb => (pair.Key, verb)))
            .ToArray();
        operations.Should().BeEquivalentTo(new[]
        {
            ("/api/events/timeline-notes", OperationType.Post),
            ("/api/events", OperationType.Post),
            ("/api/events", OperationType.Get),
            ("/api/events/{id}/reschedule", OperationType.Post),
            ("/api/events/{id}/cancel", OperationType.Post),
            ("/api/events/{id}/participants", OperationType.Post),
            ("/api/events/{id}/participants/{memberId}", OperationType.Delete),
            ("/api/events/{id}/reminders", OperationType.Post),
            ("/api/events/{id}/reminders/{minutesBefore}", OperationType.Delete),
            ("/api/events/{id}/reminders/{minutesBefore}", OperationType.Put),
            ("/api/events/reminder-times", OperationType.Get),
            ("/api/events/conflicts", OperationType.Get),
            ("/api/events/plans", OperationType.Get),
            ("/api/events/{id}/suggest-participants", OperationType.Get),
            ("/api/events/{id}/alternative-times", OperationType.Get),
            ("/api/families/{familyId}/members/{memberId}/agenda", OperationType.Get),
            ("/api/families/{familyId}/external-calendar-statuses", OperationType.Get),
            (Connections + "/outlook/auth-url", OperationType.Get),
            (Connections + "/google/auth-url", OperationType.Get),
            (Connections, OperationType.Get),
            (Connections + "/{connectionId}", OperationType.Get),
            (Connections + "/outlook", OperationType.Post),
            (Connections + "/google", OperationType.Post),
            (Connections + "/{connectionId}", OperationType.Put),
            (Connections + "/{connectionId}/sync", OperationType.Post),
            (Connections + "/sync", OperationType.Post),
            (Connections + "/{connectionId}", OperationType.Delete),
            ("/api/families/{familyId}/members/{memberId}/external-calendar-entries/{entryId}", OperationType.Get),
            ("/api/calendar/subscriptions", OperationType.Post),
            ("/api/calendar/subscriptions", OperationType.Get),
            ("/api/calendar/subscriptions/{subscriptionId}", OperationType.Delete),
            ("/calendar/subscriptions/{token}.ics", OperationType.Get),
        });

        (await host.Client.GetAsync($"/api/events/plans?familyId={Guid.NewGuid()}")).StatusCode
            .Should().Be(HttpStatusCode.Unauthorized);
    }
}
