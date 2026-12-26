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
                var reading = await dispatcher.Dispatch(new Query(principal, body.Room, body.Kind, body.Home), cancellationToken);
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

    internal sealed record Query(AgentPrincipal Agent, string Room, string Kind, string? Home) : IQuery<HomeReadToolResponse>;

    internal sealed class Validator : IValidator<Query>
    {
        public Task<ValidationResult> Validate(Query instance, CancellationToken cancellationToken) =>
            Task.FromResult(string.IsNullOrWhiteSpace(instance.Room) || string.IsNullOrWhiteSpace(instance.Kind)
                    || instance.Room.Length > MaxRoomAndHomeLength || instance.Kind.Length > MaxKindLength || instance.Home?.Length > MaxRoomAndHomeLength
                ? ValidationResult.Failure("home.question_invalid")
                : ValidationResult.Success());
    }

    internal sealed class Handler(IUserFamilyAccessReader households, IHomeConversations homes) : IQueryHandler<Query, HomeReadToolResponse>
    {
        public async Task<HomeReadToolResponse> Handle(Query query, CancellationToken cancellationToken)
        {
            // The principal's member is the account behind the request. Its household is read from the core, not from the agent.
            if (await households.GetFamilyIdForUserAsync(query.Agent.MemberId, cancellationToken) is not { } family)
                return new("Unavailable", null, nameof(HomeUnavailableReason.NotAvailable), null);

            var answer = await homes.ReadAsync(new HomeAsker(family, query.Agent.MemberId, HomeChannel.WebChats), new HomeReadQuestion(query.Room, query.Kind, query.Home), cancellationToken);
            return new(answer.Outcome.ToString(), answer.Reading is { } r
                    ? new HomeReadingDto(r.Home, r.Room, r.Kind, r.Value, r.Unit, r.Source, r.ObservedAt, (long)r.Age.TotalSeconds) : null,
                answer.Reason?.ToString(), answer.Homes);
        }
    }
}
