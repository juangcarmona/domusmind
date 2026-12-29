using System.Security.Claims;
using System.Text.RegularExpressions;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

internal static partial class InspectAgentHomeSetup
{
    private static readonly AgentToolRequirement RequiredTool = new(ToolNames.InspectHomeSetup);

    internal const string Path = "/api/agent/home/setup";
    private const int Limit = 12;

    public static void MapAgentEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost(Path, async (HomeSetupToolRequest body, ClaimsPrincipal user, IAgentAuthority authority,
                IWorkLeases leases, IQueryDispatcher dispatcher, CancellationToken ct) =>
            {
                var derived = await authority.DeriveAsync(AgentWorkAccess.SubjectOf(user), ct);
                if (derived.Principal is not { } principal) return AgentRefusals.Of(derived.Refusal);
                if (!RequiredTool.Allows(principal)) return Results.StatusCode(StatusCodes.Status403Forbidden);
                if (!await leases.IsCurrentAsync(principal.ItemId, principal.Generation, ct)) return Results.Conflict();

                var report = await dispatcher.Dispatch(new Query(principal, body), ct);
                if (!await leases.IsCurrentAsync(principal.ItemId, principal.Generation, ct)) return Results.Conflict();
                return report is null ? Results.StatusCode(StatusCodes.Status403Forbidden) : Results.Ok(report);
            })
            .RequireAuthorization(AgentWorkAccess.Policy)
            .WithMetadata(RequiredTool)
            .WithTags("Agent host")
            .Produces<HomeSetupToolResponse>()
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Query(AgentPrincipal Agent, HomeSetupToolRequest Filter) : IQuery<HomeSetupToolResponse?>;

    [GeneratedRegex(@"\A[a-z0-9_]{1,60}\z", RegexOptions.CultureInvariant)]
    private static partial Regex DomainPattern();

    internal sealed class Validator : IValidator<Query>
    {
        public Task<ValidationResult> Validate(Query query, CancellationToken cancellationToken)
        {
            var input = query.Filter;
            var valid = !string.IsNullOrWhiteSpace(input.Home) && input.Home.Length <= ReadHome.MaxRoomAndHomeLength
                && input.Domain is not null && DomainPattern().IsMatch(input.Domain)
                && input.Room is not { Length: > ReadHome.MaxRoomAndHomeLength }
                && (input.EntityId is null || input.EntityId.Length <= 255 && input.EntityId.StartsWith(input.Domain + ".", StringComparison.Ordinal))
                && (input.Verb is null || OfferHomeAction.TryVerb(input.Verb, out _));
            return Task.FromResult(valid ? ValidationResult.Success() : ValidationResult.Failure("home.question_invalid"));
        }
    }

    internal sealed class Handler(OperationDbContext db, IUserFamilyAccessReader households, IHomeMembers members,
        IHomeReadingAdapter reading, IHomeActionAdapter actions, IHouseholdProposalAdmission admission) : IQueryHandler<Query, HomeSetupToolResponse?>
    {
        public async Task<HomeSetupToolResponse?> Handle(Query query, CancellationToken ct)
        {
            var account = query.Agent.MemberId;
            if (await households.GetFamilyIdForUserAsync(account, ct) is not { } family
                || await members.FindLinkedAsync(family, account, ct) is not { IsManager: true })
                return null;

            var input = query.Filter;
            var homeName = input.Home.ToUpperInvariant();
            var found = await db.HomeAssistantConnections.AsNoTracking().Include(home => home.Entities).Include(home => home.Operations)
                .Where(home => home.AssignedFamilyId == family && home.Name.ToUpper() == homeName)
                .ToListAsync(ct);
            if (found.Count == 0) return new("HomeNotFound", input.Home, [], false);
            if (found.Select(home => home.HomeId).Distinct().Skip(1).Any())
                return new("AmbiguousHome", input.Home, [], false);

            var candidates = found.SelectMany(home => home.Entities
                    .Where(entity => entity.Present && entity.EntityId.StartsWith(input.Domain + ".", StringComparison.Ordinal)
                        && (input.EntityId is null || entity.EntityId == input.EntityId)
                        && (input.Room is null || entity.Room is null || string.Equals(input.Room, entity.Room, StringComparison.OrdinalIgnoreCase)))
                    .Select(entity => (Home: home, Entity: entity)))
                .OrderBy(item => item.Entity.EntityId, StringComparer.Ordinal).ThenBy(item => item.Home.Id)
                .Take(Limit + 1).ToArray();
            var proposalsOpen = input.Verb is null || await admission.IsOpenAsync(family, ct);
            if (await households.GetFamilyIdForUserAsync(account, ct) != family
                || await members.FindLinkedAsync(family, account, ct) is not { IsManager: true })
                return null;

            var ids = found.Select(home => home.Id).ToArray();
            var revisions = await db.HomeAssistantConnections.AsNoTracking().Where(home => ids.Contains(home.Id) && home.AssignedFamilyId == family)
                .ToDictionaryAsync(home => home.Id, home => home.Revision, ct);
            if (found.Any(home => !revisions.TryGetValue(home.Id, out var revision) || revision != home.Revision))
                return new("SetupChanged", input.Home, [], false);

            var unique = candidates.Length == 1;
            return new("Inspected", found[0].Name, candidates.Take(Limit)
                .Select(match => Describe(match.Home, match.Entity, family, input, unique, proposalsOpen)).ToArray(), candidates.Length > Limit);
        }

        private HomeSetupEntityToolItem Describe(HomeAssistantConnection home, HomeAssistantEntity entity, Guid family,
            HomeSetupToolRequest input, bool unique, bool proposalsOpen)
        {
            var read = entity.Restricted ? "Restricted" : entity.Reason(home.Configured && reading.IsConfigured(home.Id), home.Enabled)
                ?? (!reading.SupportsEntity(entity.EntityId) ? "Entity reading unsupported"
                    : !home.CanUse("read-state", reading.RequiredDefinition) ? "Read operation requires review or verification"
                    : !home.OpenedToFamily || home.OpenedFamilyId != family ? "Household access closed" : "Readable");
            string? action = null;
            if (input.Verb is { } verb && OfferHomeAction.TryVerb(verb, out var parsed))
                action = actions.OperationFor(entity.EntityId, parsed) is not { } operation ? "Action unsupported by DomusMind"
                    : !home.CanUse(operation.Key, operation.Definition) ? "Action service requires review or verification"
                    : read != "Readable" ? "Reading or classification required"
                    : !proposalsOpen ? "Household agents stopped" : "Available with confirmation in Chats";

            string? path = null;
            if (unique && !entity.Classified && !entity.Restricted)
            {
                var room = Uri.EscapeDataString(entity.Room ?? input.Room ?? "");
                var kind = Uri.EscapeDataString(input.Domain == "climate" ? "thermostat" : input.Domain);
                path = $"/homes/{home.HomeId:D}/manage?connection={home.Id:D}&entity={Uri.EscapeDataString(entity.EntityId)}&room={room}&kind={kind}";
            }

            return new(entity.EntityId, entity.Room, entity.Kind, read, action, path);
        }
    }
}
