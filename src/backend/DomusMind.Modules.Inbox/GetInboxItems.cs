using DomusMind.Modules.Inbox.Persistence;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Family;
using DomusMind.Domain.Inbox;
using DomusMind.Modules.Inbox.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Inbox;

internal static class GetInboxItems
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/inbox", async (Guid familyId, ICurrentUser user,
            IQueryDispatcher queries, CancellationToken ct) =>
        {
            try { return Results.Ok(await queries.Dispatch(new Query(familyId, user.UserId!.Value), ct)); }
            catch (UnauthorizedAccessException) { return Results.Forbid(); }
        })
        .RequireAuthorization()
        .WithTags("Inbox")
        .Produces<IReadOnlyList<InboxItemModel>>(StatusCodes.Status200OK);

    internal sealed record Query(Guid FamilyId, Guid UserId) : IQuery<IReadOnlyList<InboxItemModel>>;

    internal sealed class Handler(InboxDbContext db, IFamilyAuthorizationService auth)
        : IQueryHandler<Query, IReadOnlyList<InboxItemModel>>
    {
        public async Task<IReadOnlyList<InboxItemModel>> Handle(Query query, CancellationToken ct)
        {
            if (!await auth.CanAccessFamilyAsync(query.UserId, query.FamilyId, ct))
                throw new UnauthorizedAccessException();
            var familyId = FamilyId.From(query.FamilyId);
            var items = await db.Set<InboxItem>().AsNoTracking().Where(x => x.FamilyId == familyId)
                .OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct);
            return items.Select(DomusMind.Application.Features.Inbox.InboxMapping.Map).ToArray();
        }
    }
}
