using System.Net;
using DomusMind.Api.Tests.Platform;
using DomusMind.Modules.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.Swagger;

namespace DomusMind.Api.Tests.Tasks;

public sealed class TasksOpenApiContractTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    [Fact]
    public async Task Task_and_routine_paths_verbs_and_models_remain_available_and_authorized()
    {
        await using var host = await AgentApiHost.StartAsync(database,
            configureApp: app => { app.MapTasksEndpoints(); return Task.CompletedTask; });
        var swagger = host.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");

        var operations = swagger.Paths
            .Where(pair => pair.Key.StartsWith("/api/tasks", StringComparison.Ordinal)
                || pair.Key.StartsWith("/api/routines", StringComparison.Ordinal))
            .SelectMany(pair => pair.Value.Operations.Keys.Select(verb => (pair.Key, verb)))
            .ToArray();
        operations.Should().BeEquivalentTo(new[]
        {
            ("/api/tasks", OperationType.Post),
            ("/api/tasks/{id}/assign", OperationType.Post),
            ("/api/tasks/{id}/complete", OperationType.Post),
            ("/api/tasks/{id}/cancel", OperationType.Post),
            ("/api/tasks/{id}/reschedule", OperationType.Post),
            ("/api/tasks/{id}/reassign", OperationType.Post),
            ("/api/tasks/{id}/unassign", OperationType.Post),
            ("/api/routines", OperationType.Get),
            ("/api/routines", OperationType.Post),
            ("/api/routines/reminder-time", OperationType.Get),
            ("/api/routines/{id}", OperationType.Put),
            ("/api/routines/{id}", OperationType.Delete),
            ("/api/routines/{id}/occurrences/{date}/move", OperationType.Put),
            ("/api/routines/{id}/occurrences/{date}/move", OperationType.Delete),
            ("/api/routines/{id}/occurrences/{date}/skip", OperationType.Put),
            ("/api/routines/{id}/occurrences/{date}/skip", OperationType.Delete),
            ("/api/routines/{id}/pause", OperationType.Post),
            ("/api/routines/{id}/resume", OperationType.Post),
        });

        swagger.Components.Schemas.Keys.Should().Contain([
            "CreateTaskRequest", "AssignTaskRequest", "RescheduleTaskRequest", "ReassignTaskRequest",
            "CreateRoutineRequest", "UpdateRoutineRequest", "RoutineListResponse"]);

        (await host.Client.PostAsync("/api/tasks/" + Guid.NewGuid() + "/complete", null))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await host.Client.GetAsync("/api/routines/reminder-time?at=07:00&familyId=" + Guid.NewGuid()))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await host.Client.GetAsync("/api/routines?familyId=" + Guid.NewGuid()))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
