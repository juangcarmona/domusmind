using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Infrastructure.Integrations.Telegram;

/// <summary>
/// Changes whether the assistant interprets what the verified group writes, within the current household read consent. It has no
/// expiry of its own: it ends when a manager withdraws it, or with the consent (BR-TELEGRAM-JOB-POLICY).
/// </summary>
internal static class AllowTelegramAssistant
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPut("/api/families/{familyId:guid}/telegram/shared-agenda/assistant", async (Guid familyId,
            AllowTelegramAssistantRequest request, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (user.UserId is not { } actor) return Results.Unauthorized();
            try { return Results.Ok(await commands.Dispatch(new Command(familyId, actor, request), ct)); }
            catch (UnauthorizedAccessException) { return Results.Forbid(); }
            catch (TelegramOperationException error) { return Results.Conflict(new { code = error.Code }); }
            catch (TelegramTransportUnavailableException)
            { return Results.Json(new { code = "telegram_unavailable" }, statusCode: StatusCodes.Status503ServiceUnavailable); }
        }).Produces<TelegramMutationResult>().Produces(StatusCodes.Status401Unauthorized).Produces(StatusCodes.Status403Forbidden)
          .Produces(StatusCodes.Status409Conflict).Produces(StatusCodes.Status503ServiceUnavailable)
          .RequireAuthorization().WithTags("Telegram");

    internal sealed record Command(Guid FamilyId, Guid UserId, AllowTelegramAssistantRequest Request) : ICommand<TelegramMutationResult>;

    internal sealed class Handler(IDomusMindDbContext db, TelegramAccess access, TelegramSharedAgenda agenda,
        TelegramAudiencePolicy audience, TelegramReadDisclosurePolicy disclosures, TimeProvider clock)
        : ICommandHandler<Command, TelegramMutationResult>
    {
        public async Task<TelegramMutationResult> Handle(Command command, CancellationToken ct)
        {
            await access.RequireManagerAsync(command.FamilyId, command.UserId, ct);
            var request = command.Request;
            var pairing = await agenda.PairingAsync(command.FamilyId, ct) ?? throw new TelegramOperationException("audience_unverified");
            var grant = await agenda.GrantAsync(pairing.Id, ct) ?? throw new TelegramOperationException("consent_review_required");
            if (grant.Id != request.GrantId || grant.Revision != request.ExpectedGrantRevision)
                throw new TelegramOperationException("configuration_changed");
            if (grant.AllowInference == request.Allow) return Result(grant);

            if (request.Allow) await RequireCurrentConsentAsync(command, pairing, grant, ct);

            // The schedule keeps its authority: it never uses the assistant, so this does not change what it may read or send.
            var previous = grant.Revision;
            grant.AllowInference = request.Allow;
            grant.Revision++;
            if (await agenda.JobAsync(pairing.Id, ct) is { } job && job.GrantId == grant.Id && job.GrantRevision == previous)
                job.GrantRevision = grant.Revision;

            db.Set<TelegramSecurityAuditRecord>().Add(new()
            {
                Id = Guid.NewGuid(), PairingId = pairing.Id, GrantId = grant.Id, ActorUserId = command.UserId,
                Action = request.Allow ? "assistant_allowed" : "assistant_withdrawn", AtUtc = clock.GetUtcNow().UtcDateTime,
            });
            await TelegramAccess.SaveAsync(db, ct);
            return Result(grant);
        }

        private async Task RequireCurrentConsentAsync(Command command, TelegramPairingRecord pairing,
            TelegramReadGrantRecord grant, CancellationToken ct)
        {
            var disclosure = await disclosures.ReadAsync(command.FamilyId, ct);
            if (disclosure.Model.Revision != command.Request.DisclosureRevision || disclosure.Route.Targets.Count == 0)
                throw new TelegramOperationException("disclosures_changed");

            var zone = await agenda.TimeZoneAsync(command.FamilyId, ct);
            if (!TelegramSharedAgenda.ConsentMatches(grant, pairing, zone, disclosure.Model.Revision))
                throw new TelegramOperationException("consent_review_required");
            if (!await audience.IsSafeAsync(pairing.Id, ct)) throw new TelegramOperationException("audience_unverified");
        }

        private static TelegramMutationResult Result(TelegramReadGrantRecord grant) =>
            new(grant.Id, grant.AllowInference ? "Allowed" : "Withdrawn");
    }
}
