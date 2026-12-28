using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Contracts.Chats;
using DomusMind.Modules.Chats.Contracts;

namespace DomusMind.Modules.Chats;

internal sealed class AssistantProviderRouteReader(IQueryDispatcher queries) : IAssistantProviderRouteReader
{
    public Task<AssistantProviderRouteResponse> GetAsync(Guid familyId, Guid userId, CancellationToken cancellationToken) =>
        queries.Dispatch(new GetAssistantProviderRoute.Query(familyId, userId), cancellationToken);
}
