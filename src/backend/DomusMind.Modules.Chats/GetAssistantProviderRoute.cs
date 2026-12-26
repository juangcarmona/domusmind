using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Chats;
using DomusMind.Modules.Chats.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Chats;

internal static class GetAssistantProviderRoute
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet(ChatAccess.Route + "/assistant/providers", async (Guid familyId, ICurrentUser currentUser,
            IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            return await ChatAccess.Respond(async () =>
                Results.Ok(await queries.Dispatch(new Query(familyId, currentUser.UserId.Value), ct)));
        }).Produces<AssistantProviderRouteResponse>().Produces(StatusCodes.Status403Forbidden)
          .Produces(StatusCodes.Status404NotFound).RequireAuthorization().WithTags(ChatAccess.Tag);
    }

    internal sealed record Query(Guid FamilyId, Guid UserId) : IQuery<AssistantProviderRouteResponse>;

    internal sealed class Handler(IHouseholdReader household, IFamilyAuthorizationService authorization,
        IAssistantProviderRouteStore routes) : IQueryHandler<Query, AssistantProviderRouteResponse>
    {
        public async Task<AssistantProviderRouteResponse> Handle(Query query, CancellationToken cancellationToken)
        {
            await ChatAccess.RequireFamilyAccessAsync(authorization, query.UserId, query.FamilyId, cancellationToken);
            var roster = await ChatAccess.RequireHouseholdAsync(household, query.FamilyId, cancellationToken);
            var member = roster.SingleOrDefault(x => x.AuthUserId == query.UserId);
            var route = await routes.GetAsync(query.FamilyId, cancellationToken);
            return AssistantProviderRouteMapping.Map(route, member?.IsManager == true);
        }
    }
}
