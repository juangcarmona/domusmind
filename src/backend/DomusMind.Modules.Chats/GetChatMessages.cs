using DomusMind.Domain.Chats;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Chats;
using DomusMind.Domain.Chats.ValueObjects;
using DomusMind.Modules.Chats.Contracts;
using DomusMind.Modules.Chats.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Chats;

internal static class GetChatMessages
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet(ChatAccess.Route + "/{threadId:guid}/messages", async (Guid threadId,
            ICurrentUser currentUser, IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            return await ChatAccess.Respond(async () =>
                Results.Ok(await queries.Dispatch(new Query(threadId, currentUser.UserId.Value), ct)));
        }).Produces<IReadOnlyList<ChatMessageModel>>().Produces(StatusCodes.Status403Forbidden)
          .Produces(StatusCodes.Status404NotFound).RequireAuthorization().WithTags(ChatAccess.Tag);
    }

    internal sealed record Query(Guid ChatThreadId, Guid UserId) : IQuery<IReadOnlyList<ChatMessageModel>>;

    internal sealed class Handler(ChatsDbContext db, IHouseholdReader household, IFamilyAuthorizationService auth)
        : IQueryHandler<Query, IReadOnlyList<ChatMessageModel>>
    {
        public async Task<IReadOnlyList<ChatMessageModel>> Handle(Query query, CancellationToken ct)
        {
            var threadId = ChatThreadId.From(query.ChatThreadId);
            var thread = await db.Threads.AsNoTracking().Include(x => x.Participants)
                .SingleOrDefaultAsync(x => x.Id == threadId && x.Kind == ChatThread.NoticesKind, ct) ?? throw new KeyNotFoundException("Chat thread was not found.");
            await ChatAccess.RequireFamilyAccessAsync(auth, query.UserId, thread.FamilyId.Value, ct);

            var roster = await ChatAccess.RequireHouseholdAsync(household, thread.FamilyId.Value, ct);
            var member = roster.SingleOrDefault(x => x.AuthUserId == query.UserId);
            if (member is null || !thread.Participants.Any(x => x.MemberId == member.Id))
                throw new UnauthorizedAccessException();

            var recent = await db.Messages.AsNoTracking().Where(x => x.ChatThreadId == query.ChatThreadId)
                .OrderByDescending(x => x.CreatedAtUtc).Take(100).ToListAsync(ct);
            var names = roster.ToDictionary(x => x.Id, x => x.DisplayName);
            return recent.OrderBy(x => x.CreatedAtUtc).Select(x => new ChatMessageModel(x.Id.Value,
                x.ChatThreadId, x.AuthorMemberId, x.AuthorType,
                x.AuthorType == "Assistant" ? x.AgentName ?? "DomusMind" : names.GetValueOrDefault(x.AuthorMemberId!.Value, "Household member"),
                x.Text, x.ReplyToMessageId, x.CreatedAtUtc, x.ProviderName, x.ProviderHosting,
                x.FallbackOccurred)).ToArray();
        }
    }
}
