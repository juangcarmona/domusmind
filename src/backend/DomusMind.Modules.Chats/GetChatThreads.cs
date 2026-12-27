using DomusMind.Domain.Chats;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Chats;
using DomusMind.Domain.Family;
using DomusMind.Modules.Chats.Contracts;
using DomusMind.Modules.Chats.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Chats;

internal static class GetChatThreads
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet(ChatAccess.Route, async (Guid familyId, ICurrentUser currentUser, IQueryDispatcher queries,
            CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            return await ChatAccess.Respond(async () =>
                Results.Ok(await queries.Dispatch(new Query(familyId, currentUser.UserId.Value), ct)));
        }).Produces<IReadOnlyList<ChatThreadModel>>().Produces(StatusCodes.Status403Forbidden)
          .Produces(StatusCodes.Status404NotFound).RequireAuthorization().WithTags(ChatAccess.Tag);
    }

    internal sealed record Query(Guid FamilyId, Guid UserId) : IQuery<IReadOnlyList<ChatThreadModel>>;

    internal sealed class Handler(ChatsDbContext db, IHouseholdReader household, IFamilyAuthorizationService auth)
        : IQueryHandler<Query, IReadOnlyList<ChatThreadModel>>
    {
        public async Task<IReadOnlyList<ChatThreadModel>> Handle(Query query, CancellationToken ct)
        {
            await ChatAccess.RequireFamilyAccessAsync(auth, query.UserId, query.FamilyId, ct);

            var familyId = FamilyId.From(query.FamilyId);
            var members = await ChatAccess.RequireHouseholdAsync(household, query.FamilyId, ct);
            var memberId = members.SingleOrDefault(x => x.AuthUserId == query.UserId)?.Id
                ?? throw new UnauthorizedAccessException();

            var threads = await db.Threads.AsNoTracking().Include(x => x.Participants)
                .Where(x => x.FamilyId == familyId && x.Kind == ChatThread.NoticesKind).OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct);
            return threads.Where(x => x.Participants.Any(p => p.MemberId == memberId))
                .Select(x => new ChatThreadModel(x.Id.Value, x.FamilyId.Value, x.Title, x.Kind,
                    x.CreatedByMemberId, x.Participants.Select(p => p.MemberId).ToArray(), x.CreatedAtUtc)).ToArray();
        }
    }
}
