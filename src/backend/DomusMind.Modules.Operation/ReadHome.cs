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

/// <summary>
/// The typed agent tool <c>read_home</c> for Chats (ADR-0022 decision 3). The core derives the member from the stored request,
/// then the household of that member; the body names only a room and a kind. Only an agent granted the tool may call it, and only
/// while its claim is live. The home is read through the same port Telegram uses, so the same grant applies.
/// </summary>
internal static class ReadHome
{
    public const string AgentPath = "/api/agent/home/read";
    internal const int MaxRoomAndHomeLength = 200;
    internal const int MaxKindLength = 100;

    public static void MapAgentEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost(AgentPath, async (
                HomeReadToolRequest body, ClaimsPrincipal user, IAgentAuthority authority, IWorkLeases leases, IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
            {
                var derived = await authority.DeriveAsync(AgentWorkAccess.SubjectOf(user), cancellationToken);
                if (derived.Principal is not { } principal) return AgentRefusals.Of(derived.Refusal);

                // A tool that is not granted is refused with an empty 403, whether or not the tool exists.
                if (!principal.MayUse(ToolNames.ReadHome)) return Results.StatusCode(StatusCodes.Status403Forbidden);
                if (!await leases.IsCurrentAsync(principal.ItemId, principal.Generation, cancellationToken)) return Results.Conflict();
                var reading = await dispatcher.Dispatch(new Query(principal, body.Room, body.Kind, body.Home, body.EntityId, body.RememberedReferenceId), cancellationToken);
                return await leases.IsCurrentAsync(principal.ItemId, principal.Generation, cancellationToken)
                    ? Results.Ok(reading)
                    : Results.Conflict();
            })
            .RequireAuthorization(AgentWorkAccess.Policy)
            .WithTags("Agent host")
            .Produces<HomeReadToolResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Query(AgentPrincipal Agent, string? Room, string? Kind, string? Home, string? EntityId = null, Guid? RememberedReferenceId = null) : IQuery<HomeReadToolResponse>;

    internal static bool ValidTarget(string? room, string? kind, string? home, string? entityId) =>
        (entityId is { Length: > 0 and <= 255 } && !string.IsNullOrWhiteSpace(entityId)
            || entityId is null && !string.IsNullOrWhiteSpace(room) && !string.IsNullOrWhiteSpace(kind))
        && room is not { Length: > MaxRoomAndHomeLength } && kind is not { Length: > MaxKindLength }
        && home is not { Length: > MaxRoomAndHomeLength };

    internal sealed class Validator : IValidator<Query>
    {
        public Task<ValidationResult> Validate(Query instance, CancellationToken cancellationToken) =>
            Task.FromResult(IsValid(instance) ? ValidationResult.Success() : ValidationResult.Failure("home.question_invalid"));

        private static bool IsValid(Query query) => query.RememberedReferenceId is { } reference
            ? reference != Guid.Empty && query is { Room: null, Kind: null, Home: null, EntityId: null }
            : ValidTarget(query.Room, query.Kind, query.Home, query.EntityId);
    }

    internal sealed class Handler(IUserFamilyAccessReader households, IHomeConversations homes,
        IPrivateAgentRequests? requests = null, IRememberedHomeReadTarget? references = null) : IQueryHandler<Query, HomeReadToolResponse>
    {
        public async Task<HomeReadToolResponse> Handle(Query query, CancellationToken cancellationToken)
        {
            // The principal's member is the account behind the request. Its household is read from the core, not from the agent.
            if (await households.GetFamilyIdForUserAsync(query.Agent.MemberId, cancellationToken) is not { } family)
                return Unavailable();

            HomeReadQuestion question = new(query.Room, query.Kind, query.Home, query.EntityId);
            if (query.RememberedReferenceId is { } reference)
            {
                if (references is null || requests is null || await requests.ReadAsync(query.Agent, cancellationToken) is not { } request
                    || request.FamilyId != family
                    || await references.ResolveAsync(family, query.Agent.MemberId, reference, cancellationToken) is not { } target)
                    return Unavailable();

                question = new(null, null, EntityId: target.EntityId, ConnectionId: target.ConnectionId);
            }

            var answer = await homes.ReadAsync(new HomeAsker(family, query.Agent.MemberId, HomeChannel.WebChats), question, cancellationToken);
            if (query.RememberedReferenceId is { } used && references is not null &&
                await references.ResolveAsync(family, query.Agent.MemberId, used, cancellationToken) is null)
                return Unavailable();

            return new(answer.Outcome.ToString(), answer.Reading is { } r
                    ? new HomeReadingDto(r.Home, r.Room, r.Kind, r.Value, r.Unit, r.Source, r.ObservedAt, (long)r.Age.TotalSeconds) : null,
                answer.Reason?.ToString(), answer.Homes);
        }

        private static HomeReadToolResponse Unavailable() =>
            new("Unavailable", null, nameof(HomeUnavailableReason.NotAvailable), null);
    }
}
