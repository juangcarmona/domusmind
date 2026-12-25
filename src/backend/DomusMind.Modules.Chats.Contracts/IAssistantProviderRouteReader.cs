using DomusMind.Contracts.Chats;

namespace DomusMind.Modules.Chats.Contracts;

/// <summary>Reads the assistant provider route as the signed-in member sees it; Inbox shows the same route.</summary>
public interface IAssistantProviderRouteReader
{
    /// <summary>Throws <see cref="UnauthorizedAccessException"/> without household access and <see cref="KeyNotFoundException"/> for an unknown household.</summary>
    Task<AssistantProviderRouteResponse> GetAsync(Guid familyId, Guid userId, CancellationToken cancellationToken);
}
