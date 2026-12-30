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
/// The typed agent tool <c>offer_home_action</c> for Chats (ADR-0022 decision 3). It only prepares an action: the member sees
/// it in Chats and confirms it there. The agent route group has no way to confirm, so an agent can never send an action.
/// </summary>
internal static class OfferHomeAction
{
    public const string AgentPath = "/api/agent/home/offer";

    private static readonly Dictionary<string, HomeActionVerb> Verbs = new(StringComparer.OrdinalIgnoreCase)
    {
        ["turn_on"] = HomeActionVerb.TurnOn, ["turn_off"] = HomeActionVerb.TurnOff, ["open"] = HomeActionVerb.Open,
        ["close"] = HomeActionVerb.Close, ["lock"] = HomeActionVerb.Lock, ["unlock"] = HomeActionVerb.Unlock,
    };

    internal static bool TryVerb(string verb, out HomeActionVerb parsed) => Verbs.TryGetValue(verb, out parsed);

    public static void MapAgentEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost(AgentPath, async (
                HomeActionToolRequest body, ClaimsPrincipal user, IAgentAuthority authority, IWorkLeases leases, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
            {
                var derived = await authority.DeriveAsync(AgentWorkAccess.SubjectOf(user), cancellationToken);
                if (derived.Principal is not { } principal) return AgentRefusals.Of(derived.Refusal);

                if (!principal.MayUse(ToolNames.OfferHomeAction)) return Results.StatusCode(StatusCodes.Status403Forbidden);
                if (!await leases.IsCurrentAsync(principal.ItemId, principal.Generation, cancellationToken)) return Results.Conflict();
                if (body.Actions is not null) return Results.BadRequest();
                var offer = await dispatcher.Dispatch(new Command(principal, body.Room, body.Kind, body.Verb ?? string.Empty, body.Home, body.EntityId), cancellationToken);
                return await leases.IsCurrentAsync(principal.ItemId, principal.Generation, cancellationToken)
                    ? Results.Ok(offer)
                    : Results.Conflict();
            })
            .RequireAuthorization(AgentWorkAccess.Policy)
            .WithTags("Agent host")
            .Produces<HomeActionToolResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(AgentPrincipal Agent, string? Room, string? Kind, string Verb, string? Home, string? EntityId = null) : ICommand<HomeActionToolResponse>;

    internal sealed class Validator : IValidator<Command>
    {
        public Task<ValidationResult> Validate(Command instance, CancellationToken cancellationToken) =>
            Task.FromResult(!ReadHome.ValidTarget(instance.Room, instance.Kind, instance.Home, instance.EntityId)
                    || instance.Verb is null || !Verbs.ContainsKey(instance.Verb)
                ? ValidationResult.Failure("home.question_invalid")
                : ValidationResult.Success());
    }

    internal sealed class Handler(IUserFamilyAccessReader households, IHomeActions actions) : ICommandHandler<Command, HomeActionToolResponse>
    {
        public async Task<HomeActionToolResponse> Handle(Command command, CancellationToken cancellationToken)
        {
            if (await households.GetFamilyIdForUserAsync(command.Agent.MemberId, cancellationToken) is not { } family)
                return new(nameof(HomeOfferStatus.NotAvailable), null, null, null);

            var answer = await actions.OfferAsync(new HomeAsker(family, command.Agent.MemberId, HomeChannel.WebChats),
                new HomeActionRequest(command.Room, command.Kind, Verbs[command.Verb], command.Home, command.EntityId), cancellationToken);
            return new(answer.Status.ToString(), answer.Offer?.Description, answer.Offer?.Code, answer.Offer?.ExpiresAt);
        }
    }
}
