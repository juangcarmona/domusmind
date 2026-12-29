using System.Security.Claims;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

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

    internal sealed class Handler(OperationDbContext db, IUserFamilyAccessReader households, IHomeMembers members,
        IHomeReadingAdapter adapter, IHomeConversations conversations) : IQueryHandler<Query, HomeEntitiesToolResponse>
    {
        public async Task<HomeEntitiesToolResponse> Handle(Query query, CancellationToken cancellationToken)
        {
            var account = query.Agent.MemberId;
            if (await households.GetFamilyIdForUserAsync(account, cancellationToken) is not { } family
                || await members.FindLinkedAsync(family, account, cancellationToken) is null)
                return new([], [], null);

            var filter = query.Filter;
            var opened = await db.HomeAssistantConnections.AsNoTracking().Include(home => home.Entities).Include(home => home.Operations)
                .Where(home => home.AssignedFamilyId == family && home.OpenedToFamily && home.OpenedFamilyId == family)
                .ToListAsync(cancellationToken);
            var homes = opened.Where(home => adapter.IsConfigured(home.Id) && home.CanUse("read-state", adapter.RequiredDefinition))
                .Where(home => filter.Home is null || string.Equals(home.Name, filter.Home, StringComparison.OrdinalIgnoreCase))
                .ToArray();
            if (homes.Length == 0) return new([], [], null);

            var page = homes.SelectMany(home => home.Entities
                    .Where(entity => entity is { Present: true, Classified: true, Restricted: false, Room: not null, Kind: not null }
                        && adapter.SupportsEntity(entity.EntityId) && PersistedHomeReadingService.Matches(entity, filter.Room, filter.Kind, null))
                    .Select(entity => new HomeEntityToolItem(home.Name, entity.Room!, entity.Kind!, entity.EntityId)))
                .Distinct().OrderBy(entity => entity.Home, StringComparer.Ordinal).ThenBy(entity => entity.EntityId, StringComparer.Ordinal)
                .Skip(filter.Offset).Take(PageSize + 1).ToArray();

            var revisions = homes.Select(home => new HomeReadRevision(home.Id, home.Revision)).ToArray();
            var asker = new HomeAsker(family, account, HomeChannel.WebChats);
            if (!await conversations.IsDisclosureCurrentAsync(asker, revisions, cancellationToken))
                return new([], [], null);

            return new(homes.Select(home => home.Name).Distinct().Order(StringComparer.Ordinal).ToArray(),
                page.Take(PageSize).ToArray(), page.Length > PageSize ? filter.Offset + PageSize : null);
        }
    }
}
