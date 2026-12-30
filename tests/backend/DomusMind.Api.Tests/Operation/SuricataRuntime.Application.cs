using System.Net.Http.Json;
using DomusMind.Api.Tests.Platform;
using DomusMind.Modules.Operation.Contracts;

namespace DomusMind.Api.Tests.Operation;

internal sealed partial class SuricataRuntime
{
    private const string ApplicationRoute = Route + "/application";
    public async Task WaitForApplicationAsync(CancellationToken ct)
    {
        while (true)
        {
            using var response = await Core.Client.SendAsync(Core.AsMember(HttpMethod.Get, ApplicationRoute + "/profile", AgentApiHost.Operator), ct);
            if (response.IsSuccessStatusCode && (await response.Content.ReadFromJsonAsync<RepositoryApplicationProfile>(ct))?.Ready == true) return;
            if (node!.IsCompleted) throw new InvalidOperationException("Application node stopped: " + NativeNodeMetadata);
            await Task.Delay(100, ct);
        }
    }
    public async Task<RepositoryApplicationPreview> ProposeApplicationAsync(RepositoryPreparationRequestView preparation, CancellationToken ct)
    {
        using var response = await Core.Client.SendAsync(Core.AsMember(HttpMethod.Post, ApplicationRoute + "/proposals", AgentApiHost.Operator,
            new NewRepositoryApplication(Guid.NewGuid(), preparation.Preview.Id, ApplicationRevision, preparation.Review!.ArtifactSha256)), ct);
        response.EnsureSuccessStatusCode(); return (await response.Content.ReadFromJsonAsync<RepositoryApplicationPreview>(ct))!;
    }
    public async Task<RepositoryApplicationAccepted> ConfirmApplicationAsync(RepositoryApplicationPreview preview, CancellationToken ct)
    {
        using var response = await Core.Client.SendAsync(Core.AsMember(HttpMethod.Post, ApplicationRoute + $"/proposals/{preview.Id}/confirm", AgentApiHost.Operator,
            new ConfirmRepositoryApplication(preview.SpecificationDigest)), ct);
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.Accepted);
        return (await response.Content.ReadFromJsonAsync<RepositoryApplicationAccepted>(ct))!;
    }
    public async Task<RepositoryApplicationRequestView> ReadApplicationAsync(Guid id, CancellationToken ct)
    {
        using var response = await Core.Client.SendAsync(Core.AsMember(HttpMethod.Get, ApplicationRoute + $"/requests/{id}", AgentApiHost.Operator), ct);
        response.EnsureSuccessStatusCode(); return (await response.Content.ReadFromJsonAsync<RepositoryApplicationRequestView>(ct))!;
    }
    public async Task<RepositoryApplicationRequestView> WaitForAppliedAsync(Guid id, CancellationToken ct)
    {
        while (true)
        {
            var result = await ReadApplicationAsync(id, ct);
            if (result.Status is "Succeeded" or "Failed" or "Refused" or "Cancelled" || result.Status == "Unknown" && result.ProcessStopped) return result;
            if (node!.IsCompleted) throw new InvalidOperationException("Application node stopped: " + NativeNodeMetadata);
            await Task.Delay(100, ct);
        }
    }
}
