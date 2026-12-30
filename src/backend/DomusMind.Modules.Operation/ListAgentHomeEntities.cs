using System.Security.Claims;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

internal static class ListAgentHomeEntities
{
    private static readonly AgentToolRequirement RequiredTool = new(ToolNames.ListHomeEntities);

    internal const string Path = "/api/agent/home/entities";
    private const int PageSize = 25;

    public static void MapAgentEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost(Path, async (
                HomeEntitiesToolRequest body, ClaimsPrincipal user, IAgentAuthority authority, IWorkLeases leases,
                IQueryDispatcher dispatcher, CancellationToken ct) =>
            {
                var derived = await authority.DeriveAsync(AgentWorkAccess.SubjectOf(user), ct);
                if (derived.Principal is not { } principal) return AgentRefusals.Of(derived.Refusal);
                if (!RequiredTool.Allows(principal)) return Results.StatusCode(StatusCodes.Status403Forbidden);
                if (!await leases.IsCurrentAsync(principal.ItemId, principal.Generation, ct)) return Results.Conflict();

                var page = await dispatcher.Dispatch(new Query(principal, body), ct);
                return await leases.IsCurrentAsync(principal.ItemId, principal.Generation, ct)
                    ? Results.Ok(page)
                    : Results.Conflict();
            })
            .RequireAuthorization(AgentWorkAccess.Policy)
            .WithMetadata(RequiredTool)
            .WithTags("Agent host")
            .Produces<HomeEntitiesToolResponse>()
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Query(AgentPrincipal Agent, HomeEntitiesToolRequest Filter) : IQuery<HomeEntitiesToolResponse>;

    internal sealed class Validator : IValidator<Query>
    {
        public Task<ValidationResult> Validate(Query query, CancellationToken cancellationToken) =>
            Task.FromResult(query.Filter.Home?.Length > ReadHome.MaxRoomAndHomeLength
                || query.Filter.Room?.Length > ReadHome.MaxRoomAndHomeLength
                || query.Filter.Kind?.Length > ReadHome.MaxKindLength
                || query.Filter.Offset is < 0 or > int.MaxValue - PageSize
                ? ValidationResult.Failure("home.question_invalid")
                : ValidationResult.Success());
    }

    internal sealed class Handler(IUserFamilyAccessReader households, IHomeConversations conversations)
        : IQueryHandler<Query, HomeEntitiesToolResponse>
    {
        public async Task<HomeEntitiesToolResponse> Handle(Query query, CancellationToken cancellationToken)
        {
            var account = query.Agent.MemberId;
            if (await households.GetFamilyIdForUserAsync(account, cancellationToken) is not { } family)
                return new([], [], null);
            var filter = query.Filter;
            var result = await conversations.ListAsync(new(family, account, HomeChannel.WebChats),
                new(filter.Home, filter.Room, filter.Kind, filter.Offset), cancellationToken);
            return new(result.Homes, result.Entities.Select(x => new HomeEntityToolItem(x.Home, x.Room, x.Kind, x.EntityId)).ToArray(), result.NextOffset);
        }
    }
}
