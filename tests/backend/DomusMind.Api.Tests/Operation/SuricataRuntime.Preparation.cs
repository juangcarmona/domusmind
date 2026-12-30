using System.Net.Http.Json;
using DomusMind.Api.Tests.Platform;
using DomusMind.Modules.Operation.Contracts;

namespace DomusMind.Api.Tests.Operation;

internal sealed partial class SuricataRuntime
{
    private const string PreparationRoute = Route + "/preparation";
    public async Task WaitForPreparationAsync(CancellationToken ct)
    {
        while (true)
        {
            using var response = await Core.Client.SendAsync(Core.AsMember(HttpMethod.Get, PreparationRoute, AgentApiHost.Operator), ct);
            if (response.IsSuccessStatusCode && (await response.Content.ReadFromJsonAsync<RepositoryPreparationProfile>(ct))?.Ready == true) return;
            if (node!.IsCompleted) throw new InvalidOperationException("Preparation node stopped: " + NativeNodeMetadata);
            await Task.Delay(100, ct);
        }
    }
    public async Task<RepositoryPreparationPreview> ProposePreparationAsync(string question, Guid id, CancellationToken ct)
    {
        using var response = await Core.Client.SendAsync(Core.AsMember(HttpMethod.Post, PreparationRoute + "/proposals", AgentApiHost.Operator,
            new NewRepositoryPreparation(id, RepositoryRevision, question)), ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<RepositoryPreparationPreview>(ct))!;
    }
    public async Task<RepositoryPreparationAccepted> ConfirmPreparationAsync(RepositoryPreparationPreview preview, CancellationToken ct)
    {
        using var response = await Core.Client.SendAsync(Core.AsMember(HttpMethod.Post, PreparationRoute + $"/proposals/{preview.Id}/confirm", AgentApiHost.Operator,
            new ConfirmRepositoryPreparation(preview.SpecificationDigest)), ct);
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.Accepted);
        return (await response.Content.ReadFromJsonAsync<RepositoryPreparationAccepted>(ct))!;
    }
    public async Task<RepositoryPreparationRequestView> ReadPreparationAsync(Guid id, CancellationToken ct)
    {
        using var response = await Core.Client.SendAsync(Core.AsMember(HttpMethod.Get, PreparationRoute + $"/requests/{id}", AgentApiHost.Operator), ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<RepositoryPreparationRequestView>(ct))!;
    }
    public async Task<RepositoryPreparationRequestView> WaitForPreparedAsync(Guid id, CancellationToken ct)
    {
        while (true)
        {
            var result = await ReadPreparationAsync(id, ct);
            if (result.Status is "Succeeded" or "Failed" or "Refused" or "Cancelled" || result.Status == "Unknown" && result.ProcessStopped) return result;
            if (node!.IsCompleted) throw new InvalidOperationException("Preparation node stopped: " + NativeNodeMetadata);
            await Task.Delay(100, ct);
        }
    }
    public async Task CancelPreparationAsync(Guid id, CancellationToken ct)
    {
        using var response = await Core.Client.SendAsync(Core.AsMember(HttpMethod.Post, PreparationRoute + $"/requests/{id}/cancel", AgentApiHost.Operator), ct);
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.Accepted);
    }
}
