using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Agents.Gmail;

internal static class ListGmailMailboxes
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/personal/gmail/connections",
            async (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                (await queries.Dispatch(new Query(user.UserId!.Value), ct)).ToHttp(Results.Ok))
            .RequireAuthorization().WithTags("Personal Gmail")
            .AddEndpointFilter(async (call, next) =>
            {
                call.HttpContext.Response.Headers.CacheControl = "no-store";
                return await next(call);
            })
            .Produces<GmailMailboxResponse[]>().Produces(401).Produces(403);

    internal sealed record Query(Guid Account) : IQuery<CallResult<GmailMailboxResponse[]>>;

    internal sealed class Handler(GmailMailboxOwnership ownership) : IQueryHandler<Query, CallResult<GmailMailboxResponse[]>>
    {
        public async Task<CallResult<GmailMailboxResponse[]>> Handle(Query query, CancellationToken ct)
        {
            if (await ownership.FindAdultAsync(query.Account, ct) is not { } owner)
                return CallResult<GmailMailboxResponse[]>.Failed(CallStatus.Forbidden);
            var results = await ownership.Mailboxes(owner).AsNoTracking().OrderBy(row => row.Address)
                .Select(row => new GmailMailboxResponse(row.Id, row.Address)).ToArrayAsync(ct);
            return CallResult<GmailMailboxResponse[]>.Ok(results);
        }
    }
}
