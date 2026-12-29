using System.Security.Claims;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

internal static class ProposeAgentHomeClassification
{
    private static readonly AgentToolRequirement RequiredTool = new(ToolNames.ProposeHomeClassification);

    internal const string Path = "/api/agent/home/classification";

    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost(Path, async (HomeClassificationToolRequest body, ClaimsPrincipal user, IAgentAuthority authority,
                [FromServices] IUserFamilyAccessReader families, HomeClassificationOffers offers, CancellationToken ct) =>
            {
                var derived = await authority.DeriveAsync(AgentWorkAccess.SubjectOf(user), ct);
                if (derived.Principal is not { } principal) return AgentRefusals.Of(derived.Refusal);
                if (!RequiredTool.Allows(principal)) return Results.StatusCode(StatusCodes.Status403Forbidden);
                if (body.Homes is not { Length: > 0 and <= HomeClassificationPlanner.MaximumHomes } homes
                    || homes.Any(name => string.IsNullOrWhiteSpace(name) || name.Length > ReadHome.MaxRoomAndHomeLength))
                    return Results.BadRequest();

                var unique = homes.Select(name => name.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
                var family = await families.GetFamilyIdForUserAsync(principal.MemberId, ct);
                var result = family is { } familyId ? await offers.PrepareAsync(familyId, principal, unique, ct) : null;
                return result is null ? Results.StatusCode(StatusCodes.Status403Forbidden) : Results.Ok(result);
            })
            .RequireAuthorization(AgentWorkAccess.Policy)
            .WithMetadata(RequiredTool)
            .WithTags("Agent host")
            .Produces<HomeClassificationToolResponse>()
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);
}
