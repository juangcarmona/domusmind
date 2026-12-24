using DomusMind.Node.Protocol;

namespace DomusMind.Node.Polling;

public sealed class CoreClient(HttpClient http)
{
    public Task EnrolAsync(string token, string nodeName, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task<IReadOnlyList<NodeRequest>> ClaimAsync(CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task ReportAsync(NodeResult result, CancellationToken cancellationToken) => throw new NotImplementedException();
}
