using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Queue;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Requests;

/// <summary>Reads durable native chats within the current household and for their owner or a manager reading a disclosed child conversation.</summary>
internal static class ReadAgentConversations
{
    internal static void MapEndpoints(IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/agent-conversations").RequireAuthorization().WithTags("Agent conversations");
        ChildChatDisclosure.MapEndpoint(group);
        group.MapGet("", async (int? offset, Guid? childId, HttpContext http, IQueryDispatcher dispatcher, CancellationToken ct) =>
            {
                http.Response.Headers.CacheControl = "no-store";
                return (await dispatcher.Dispatch(new List(offset ?? 0, childId), ct)).ToHttp(Results.Ok);
            })
            .Produces<IReadOnlyList<AgentConversationSummary>>()
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);
        group.MapGet("/{id:guid}", async (Guid id, int? offset, Guid? childId, HttpContext http, IQueryDispatcher dispatcher, CancellationToken ct) =>
            {
                http.Response.Headers.CacheControl = "no-store";
                return (await dispatcher.Dispatch(new Detail(id, offset ?? 0, childId), ct)).ToHttp(Results.Ok);
            })
            .Produces<AgentConversation>()
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound);
    }

    internal sealed record List(int Offset, Guid? ChildId) : IQuery<CallResult<IReadOnlyList<AgentConversationSummary>>>;
    internal sealed record Detail(Guid Id, int Offset, Guid? ChildId) : IQuery<CallResult<AgentConversation>>;

    internal sealed class Handler(ICurrentUser user, IUserFamilyAccessReader households, WorkQueue queue, IHouseholdReader members, AgentDocumentEvidence evidence)
        : IQueryHandler<List, CallResult<IReadOnlyList<AgentConversationSummary>>>, IQueryHandler<Detail, CallResult<AgentConversation>>
    {
        public async Task<CallResult<IReadOnlyList<AgentConversationSummary>>> Handle(List query, CancellationToken ct)
        {
            if (query.Offset < 0) return CallResult<IReadOnlyList<AgentConversationSummary>>.Failed(CallStatus.Invalid);
            if (user.UserId is not { } owner)
                return CallResult<IReadOnlyList<AgentConversationSummary>>.Failed(CallStatus.Unauthorized);
            if (await households.GetFamilyIdForUserAsync(owner, ct) is not { } household)
                return CallResult<IReadOnlyList<AgentConversationSummary>>.Failed(CallStatus.Forbidden);
            var childOnly = query.ChildId is not null;
            if (await VisibleOwnerAsync(household, owner, query.ChildId, ct) is not { } target)
                return CallResult<IReadOnlyList<AgentConversationSummary>>.Failed(CallStatus.Forbidden);
            var results = await queue.ListConversationsAsync(household, target, query.Offset, ct, childOnly);
            if (childOnly && await VisibleOwnerAsync(household, owner, query.ChildId, ct) != target)
                return CallResult<IReadOnlyList<AgentConversationSummary>>.Failed(CallStatus.Forbidden);
            return CallResult<IReadOnlyList<AgentConversationSummary>>.Ok(results);
        }

        public async Task<CallResult<AgentConversation>> Handle(Detail query, CancellationToken ct)
        {
            if (query.Offset < 0) return CallResult<AgentConversation>.Failed(CallStatus.Invalid);
            if (user.UserId is not { } owner) return CallResult<AgentConversation>.Failed(CallStatus.Unauthorized);
            if (await households.GetFamilyIdForUserAsync(owner, ct) is not { } household)
                return CallResult<AgentConversation>.Failed(CallStatus.NotFound);

            if (await VisibleOwnerAsync(household, owner, query.ChildId, ct) is not { } target)
                return CallResult<AgentConversation>.Failed(CallStatus.NotFound);

            bool? disclosedChild = query.ChildId is null ? null : true;
            var items = await queue.ReadConversationAsync(household, target, query.Id, query.Offset, ct, disclosedChild);
            if (items.Count == 0 && (query.Offset == 0 || !await queue.HasConversationAsync(household, target, query.Id, ct, disclosedChild)))
                return CallResult<AgentConversation>.Failed(CallStatus.NotFound);

            var page = items.Take(WorkQueue.ConversationPageSize).Reverse().ToArray();
            var parts = await queue.ReadConversationContributionsAsync([.. page.Select(item => item.Id)], ct);
            var turns = new List<AgentConversationTurn>(page.Length);
            foreach (var item in page)
            {
                var response = GetAgentRequest.ToResponse(item, parts.GetValueOrDefault(item.Id) ?? []);
                if ((response.Answer is not null || response.Shopping is not null) && !await evidence.CanDiscloseAsync(item, owner, ct))
                    response = AgentDocumentEvidence.Withhold(response);
                turns.Add(new(AgentRequestPayload.TextOf(item.Payload), item.CreatedAt, response));
            }
            if (disclosedChild == true && await VisibleOwnerAsync(household, owner, query.ChildId, ct) != target)
                return CallResult<AgentConversation>.Failed(CallStatus.NotFound);
            return CallResult<AgentConversation>.Ok(new AgentConversation(query.Id, turns, items.Count > WorkQueue.ConversationPageSize));
        }

        private async Task<Guid?> VisibleOwnerAsync(Guid household, Guid viewer, Guid? childId, CancellationToken ct)
        {
            if (childId is null) return viewer;
            if (await households.GetFamilyIdForUserAsync(viewer, ct) != household
                || await members.FindMemberByAccountAsync(household, viewer, ct) is not { Role: "Adult", IsManager: true }
                || await members.FindMemberAsync(household, childId.Value, ct) is not { Role: "Child", AuthUserId: { } child }
                || await households.GetFamilyIdForUserAsync(child, ct) != household)
                return null;

            return child;
        }
    }
}

internal sealed record AgentConversationSummary(Guid Id, string Title, DateTimeOffset UpdatedAt);
internal sealed record AgentConversation(Guid Id, IReadOnlyList<AgentConversationTurn> Turns, bool HasOlder);
internal sealed record AgentConversationTurn(string Text, DateTimeOffset CreatedAt, AgentRequestResponse Request);
