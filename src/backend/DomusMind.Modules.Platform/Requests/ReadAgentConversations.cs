using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Queue;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Requests;

/// <summary>Reads durable native chats within the current household and only for the conversation owner.</summary>
internal static class ReadAgentConversations
{
    internal static void MapEndpoints(IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/agent-conversations").RequireAuthorization().WithTags("Agent conversations");
        group.MapGet("", async (int? offset, HttpContext http, IQueryDispatcher dispatcher, CancellationToken ct) =>
            {
                http.Response.Headers.CacheControl = "no-store";
                return (await dispatcher.Dispatch(new List(offset ?? 0), ct)).ToHttp(Results.Ok);
            })
            .Produces<IReadOnlyList<AgentConversationSummary>>()
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);
        group.MapGet("/{id:guid}", async (Guid id, int? offset, HttpContext http, IQueryDispatcher dispatcher, CancellationToken ct) =>
            {
                http.Response.Headers.CacheControl = "no-store";
                return (await dispatcher.Dispatch(new Detail(id, offset ?? 0), ct)).ToHttp(Results.Ok);
            })
            .Produces<AgentConversation>()
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound);
    }

    internal sealed record List(int Offset) : IQuery<CallResult<IReadOnlyList<AgentConversationSummary>>>;
    internal sealed record Detail(Guid Id, int Offset) : IQuery<CallResult<AgentConversation>>;

    internal sealed class Handler(ICurrentUser user, IUserFamilyAccessReader households, WorkQueue queue)
        : IQueryHandler<List, CallResult<IReadOnlyList<AgentConversationSummary>>>, IQueryHandler<Detail, CallResult<AgentConversation>>
    {
        public async Task<CallResult<IReadOnlyList<AgentConversationSummary>>> Handle(List query, CancellationToken ct)
        {
            if (query.Offset < 0) return CallResult<IReadOnlyList<AgentConversationSummary>>.Failed(CallStatus.Invalid);
            if (user.UserId is not { } owner)
                return CallResult<IReadOnlyList<AgentConversationSummary>>.Failed(CallStatus.Unauthorized);
            if (await households.GetFamilyIdForUserAsync(owner, ct) is not { } household)
                return CallResult<IReadOnlyList<AgentConversationSummary>>.Failed(CallStatus.Forbidden);
            return CallResult<IReadOnlyList<AgentConversationSummary>>.Ok(await queue.ListConversationsAsync(household, owner, query.Offset, ct));
        }

        public async Task<CallResult<AgentConversation>> Handle(Detail query, CancellationToken ct)
        {
            if (query.Offset < 0) return CallResult<AgentConversation>.Failed(CallStatus.Invalid);
            if (user.UserId is not { } owner) return CallResult<AgentConversation>.Failed(CallStatus.Unauthorized);
            if (await households.GetFamilyIdForUserAsync(owner, ct) is not { } household)
                return CallResult<AgentConversation>.Failed(CallStatus.NotFound);

            var items = await queue.ReadConversationAsync(household, owner, query.Id, query.Offset, ct);
            if (items.Count == 0 && (query.Offset == 0 || !await queue.HasConversationAsync(household, owner, query.Id, ct)))
                return CallResult<AgentConversation>.Failed(CallStatus.NotFound);

            var page = items.Take(WorkQueue.ConversationPageSize).Reverse().ToArray();
            var parts = await queue.ReadConversationContributionsAsync([.. page.Select(item => item.Id)], ct);
            var turns = page.Select(item => new AgentConversationTurn(AgentRequestPayload.TextOf(item.Payload), item.CreatedAt,
                GetAgentRequest.ToResponse(item, parts.GetValueOrDefault(item.Id) ?? []))).ToArray();
            return CallResult<AgentConversation>.Ok(new AgentConversation(query.Id, turns, items.Count > WorkQueue.ConversationPageSize));
        }
    }
}

internal sealed record AgentConversationSummary(Guid Id, string Title, DateTimeOffset UpdatedAt);
internal sealed record AgentConversation(Guid Id, IReadOnlyList<AgentConversationTurn> Turns, bool HasOlder);
internal sealed record AgentConversationTurn(string Text, DateTimeOffset CreatedAt, AgentRequestResponse Request);
