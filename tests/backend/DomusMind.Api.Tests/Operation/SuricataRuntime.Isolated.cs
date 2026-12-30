using System.Net.Http.Json;
using System.Text.Json.Nodes;
using DomusMind.Modules.ModelGateway.Contracts;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using DomusMind.Api.Tests.Platform;

namespace DomusMind.Api.Tests.Operation;

internal sealed partial class SuricataRuntime
{
    private void ConfigureNodeExecution(IServiceCollection services, string model)
    {
        if (execution is null) return;
        services.PostConfigure<OperationOptions>(options => { options.IsolatedDiagnosisEnabled = true; options.IsolatedDiagnosisModel = model;
            options.RepositoryPreparationEnabled = PreparationEnabled; options.RepositoryPreparationModel = PreparationEnabled ? model : "";
            options.RepositoryApplicationEnabled = ApplicationEnabled; });
        var ports = new CoreWorkPorts(Core.Services);
        services.AddSingleton<IWorkLeases>(ports);
        services.AddSingleton<IWorkChatCompletion>(ports);
    }

    public async Task WaitForExecutorAsync(CancellationToken ct)
    {
        while (true)
        {
            await using var scope = Core.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
            if (await db.Nodes.AsNoTracking().AnyAsync(n => n.Id == NodeId && n.ExecutionReady && n.ExecutionSeenAt > DateTimeOffset.UtcNow.AddSeconds(-10), ct)) return;
            if (node!.IsCompleted) throw new InvalidOperationException("The node loop stopped.");
            await Task.Delay(100, ct);
        }
    }

    public async Task<Guid> SubmitIsolatedAsync(string question, CancellationToken ct)
    {
        using var submitted = await Core.Client.SendAsync(Core.AsMember(HttpMethod.Post, Route + "/isolated/requests", AgentApiHost.Operator,
            new NewOperatorQuestion(question, Guid.NewGuid(), IsolatedRevision)), ct);
        submitted.EnsureSuccessStatusCode();
        return (await submitted.Content.ReadFromJsonAsync<OperatorQuestionAccepted>(ct))!.Id;
    }

    public async Task<OperatorIsolatedQuestionView> ReadIsolatedAsync(Guid id, CancellationToken ct)
    {
        using var response = await Core.Client.SendAsync(Core.AsMember(HttpMethod.Get, $"{Route}/isolated/requests/{id}", AgentApiHost.Operator), ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<OperatorIsolatedQuestionView>(ct))!;
    }

    public async Task CancelIsolatedAsync(Guid id, CancellationToken ct)
    {
        using var response = await Core.Client.SendAsync(Core.AsMember(HttpMethod.Post, $"{Route}/isolated/requests/{id}/cancel", AgentApiHost.Operator), ct);
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.Accepted);
    }

    public async Task<OperatorIsolatedQuestionView> WaitForIsolatedAsync(Guid id, CancellationToken ct)
    {
        while (true)
        {
            var result = await ReadIsolatedAsync(id, ct);
            if (result.Status is "completed" or "failed" or "expired" or "Cancelled" or "Refused" or "Failed"
                || result.Status == "Unknown" && result.Execution?.ProcessStopped == true) return result;
            await Task.Delay(100, ct);
        }
    }

    public async Task<Guid> QueueOrdinaryReadingAsync(CancellationToken ct)
    {
        await using var scope = Core.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
        return (await new RequestReading.Handler(db, TimeProvider.System).Handle(new(NodeId, "uptime", [], "isolated-concurrency-qualification"), ct)).RequestId;
    }

    public async Task<bool> OrdinaryFinishedAsync(Guid request, CancellationToken ct)
    {
        await using var scope = Core.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<OperationDbContext>().Requests.AsNoTracking()
            .AnyAsync(row => row.Id == request && row.State == DomusMind.Modules.Operation.Domain.RequestState.Completed && row.Outcome == "Succeeded", ct);
    }

    private sealed class CoreWorkPorts(IServiceProvider core) : IWorkLeases, IWorkChatCompletion
    {
        public async Task<bool> IsCurrentAsync(Guid id, int generation, CancellationToken ct)
        {
            await using var scope = core.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<IWorkLeases>().IsCurrentAsync(id, generation, ct);
        }

        public async Task<WorkChatCompletionResponse> CompleteAsync(Guid id, int generation, JsonObject request, CancellationToken ct)
        {
            await using var scope = core.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<IWorkChatCompletion>().CompleteAsync(id, generation, request, ct);
        }
    }
}
