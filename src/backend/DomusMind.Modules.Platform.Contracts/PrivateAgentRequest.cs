namespace DomusMind.Modules.Platform.Contracts;

/// <summary>The original member-authored request for a live private Chats claim.</summary>
public sealed record PrivateAgentRequest(Guid FamilyId, Guid AccountId, Guid RequestId, string Text);

public interface IPrivateAgentRequests
{
    Task<PrivateAgentRequest?> ReadAsync(AgentPrincipal agent, CancellationToken cancellationToken);
}

/// <summary>Excludes old statements whose reuse is governed by their owning module.</summary>
public interface IPrivateRequestContextFilter
{
    bool ExcludeEarlierQuestion(string text);
}
