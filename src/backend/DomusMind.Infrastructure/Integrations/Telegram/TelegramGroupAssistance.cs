using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Integrations.Telegram;

/// <summary>
/// The one consent of a manager for the verified group: the bot reads what the household shares, understands what is written to it
/// and prepares changes that the person who asks confirms (BR-TELEGRAM-JOB-POLICY, BR-FAMILY-ACTION-CONFIRMATION).
/// </summary>
internal static class TelegramGroupAssistance
{
    private const string Route = "/api/families/{familyId:guid}/telegram/assistance";

    internal static void MapEndpoints(IEndpointRouteBuilder routes)
    {
        routes.MapGet(Route, (Guid familyId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                RespondAsync(user, async actor => Results.Ok(await queries.Dispatch(new Query(familyId, actor), ct))))
            .Produces<TelegramAssistance>().Produces(StatusCodes.Status401Unauthorized).Produces(StatusCodes.Status403Forbidden)
            .RequireAuthorization().WithTags("Telegram");
        routes.MapPut(Route, (Guid familyId, SetTelegramAssistanceRequest request, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                RespondAsync(user, async actor => Results.Ok(await commands.Dispatch(new Command(familyId, actor, request), ct))))
            .Produces<TelegramMutationResult>().Produces(StatusCodes.Status401Unauthorized).Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict).Produces(StatusCodes.Status503ServiceUnavailable)
            .RequireAuthorization().WithTags("Telegram");
    }

    private static async Task<IResult> RespondAsync(ICurrentUser user, Func<Guid, Task<IResult>> action)
    {
        if (user.UserId is not { } actor) return Results.Unauthorized();
        try { return await action(actor); }
        catch (UnauthorizedAccessException) { return Results.Forbid(); }
        catch (TelegramOperationException error) { return Results.Conflict(new { code = error.Code }); }
        catch (TelegramTransportUnavailableException)
        { return Results.Json(new { code = "telegram_unavailable" }, statusCode: StatusCodes.Status503ServiceUnavailable); }
    }

    internal sealed record Query(Guid FamilyId, Guid UserId) : IQuery<TelegramAssistance>;

    internal sealed class QueryHandler(TelegramAccess access, TelegramSharedAgenda agenda, TelegramReadDisclosurePolicy disclosures)
        : IQueryHandler<Query, TelegramAssistance>
    {
        public async Task<TelegramAssistance> Handle(Query query, CancellationToken cancellationToken)
        {
            await access.RequireMemberAsync(query.FamilyId, query.UserId, cancellationToken);
            var disclosure = await disclosures.ReadAsync(cancellationToken);
            var zone = await agenda.TimeZoneAsync(query.FamilyId, cancellationToken);
            var pairing = await agenda.PairingAsync(query.FamilyId, cancellationToken);
            var grant = pairing is null ? null : await agenda.GrantAsync(pairing.Id, cancellationToken);
            var current = grant is not null && TelegramSharedAgenda.ConsentMatches(grant, pairing!, zone, disclosure.Revision)
                && await IsManagerAsync(query.FamilyId, grant.AuthorizerUserId, cancellationToken);
            var allowed = current && grant!.AllowInference && TelegramShoppingAuthority.CanChangeShoppingProducts(pairing!);
            return new(allowed, grant is not null && !allowed ? "consent_review_required" : null, zone, disclosure.Revision, disclosure.Providers);
        }

        private async Task<bool> IsManagerAsync(Guid family, Guid user, CancellationToken ct)
        {
            try { return (await access.RequireManagerAsync(family, user, ct)).IsManager; }
            catch (UnauthorizedAccessException) { return false; }
        }
    }

    internal sealed record Command(Guid FamilyId, Guid UserId, SetTelegramAssistanceRequest Request) : ICommand<TelegramMutationResult>;

    internal sealed class CommandHandler(IDomusMindDbContext db, TelegramAccess access, TelegramSharedAgenda agenda, TelegramAudiencePolicy audience,
        TelegramReadDisclosurePolicy disclosures, TelegramPublicationConfiguration publications, TimeProvider clock)
        : ICommandHandler<Command, TelegramMutationResult>
    {
        public async Task<TelegramMutationResult> Handle(Command command, CancellationToken cancellationToken)
        {
            await access.RequireManagerAsync(command.FamilyId, command.UserId, cancellationToken);
            var request = command.Request;
            var pairing = await db.Set<TelegramPairingRecord>().SingleOrDefaultAsync(item => item.Id == request.PairingId
                && item.FamilyId == command.FamilyId && item.State != "Revoked", cancellationToken) ?? throw new TelegramOperationException("not_paired");
            if (pairing.Generation != request.PairingGeneration) throw new TelegramOperationException("configuration_changed");

            var now = clock.GetUtcNow().UtcDateTime;
            var grant = await agenda.GrantAsync(pairing.Id, cancellationToken);
            var job = await agenda.JobAsync(pairing.Id, cancellationToken);
            await EndEarlierPermissionsAsync(pairing.Id, now, cancellationToken);
            pairing.Revision++;
            pairing.FamilyActionConsentRevision++;

            if (request.Allow)
            {
                grant = await AllowAsync(command, pairing, grant, now, cancellationToken);
                if (job is { State: "Enabled" } && job.GrantId == grant.Id) Follow(job, grant, pairing, command.UserId);
            }
            else
            {
                Withdraw(pairing, grant, now);
                if (job is { State: "Enabled" }) TelegramPublicationConfiguration.Pause(job, "grant_unavailable");
            }

            db.Set<TelegramSecurityAuditRecord>().Add(new()
            {
                Id = Guid.NewGuid(), PairingId = pairing.Id, GrantId = grant?.Id, ActorUserId = command.UserId,
                Action = request.Allow ? "assistance_allowed" : "assistance_withdrawn", AtUtc = now,
            });
            if (job is null) await TelegramAccess.SaveAsync(db, cancellationToken);
            else await publications.SaveAsync(job, command.UserId, request.Allow ? "job_consent_renewed" : "job_paused", cancellationToken);
            return new(pairing.Id, request.Allow ? "Allowed" : "Withdrawn");
        }

        private async Task<TelegramReadGrantRecord> AllowAsync(Command command, TelegramPairingRecord pairing, TelegramReadGrantRecord? grant,
            DateTime now, CancellationToken ct)
        {
            var disclosure = await disclosures.ReadAsync(ct);
            if (disclosure.Revision != command.Request.DisclosureRevision) throw new TelegramOperationException("disclosures_changed");
            var zone = await agenda.TimeZoneAsync(command.FamilyId, ct) ?? throw new TelegramOperationException("household_time_zone_required");
            if (pairing.State != "Verified" || !await audience.IsSafeAsync(pairing.Id, ct)) throw new TelegramOperationException("audience_unverified");

            if (grant is null)
            {
                grant = new() { Id = Guid.NewGuid(), PairingId = pairing.Id, FamilyId = pairing.FamilyId, ResourceIdsJson = TelegramSharedAgenda.Resources };
                db.Set<TelegramReadGrantRecord>().Add(grant);
            }
            else grant.Revision++;

            grant.CapabilitiesJson = TelegramSharedAgenda.Capabilities;
            grant.AllowInference = true;
            grant.CreatedAtUtc = now;
            grant.AuthorizerUserId = command.UserId;
            grant.PairingGeneration = pairing.Generation;
            grant.ReadTimeZone = zone;
            grant.DisclosedRouteRevision = disclosure.Revision;

            pairing.FamilyActionAuthorizerUserId = command.UserId;
            pairing.FamilyActionConsentGeneration = pairing.Generation;
            pairing.FamilyActionDisclosureRevision = TelegramShoppingAuthority.CurrentFamilyActionDisclosure;
            return grant;
        }

        private static void Withdraw(TelegramPairingRecord pairing, TelegramReadGrantRecord? grant, DateTime now)
        {
            pairing.FamilyActionAuthorizerUserId = null;
            pairing.FamilyActionConsentGeneration = null;
            pairing.FamilyActionDisclosureRevision = 0;
            if (grant is null) return;
            grant.RevokedAtUtc = now;
            grant.Revision++;
        }

        /// <summary>The daily summary keeps going under the renewed consent. It never uses the assistant.</summary>
        private static void Follow(TelegramPublicationJobRecord job, TelegramReadGrantRecord grant, TelegramPairingRecord pairing, Guid manager)
        {
            job.GrantRevision = grant.Revision;
            job.DisclosedRouteRevision = grant.DisclosedRouteRevision;
            job.PairingGeneration = pairing.Generation;
            job.AuthorizedByUserId = manager;
        }

        private async Task EndEarlierPermissionsAsync(Guid pairing, DateTime now, CancellationToken ct)
        {
            foreach (var earlier in await db.Set<TelegramReadGrantRecord>().Where(item => item.PairingId == pairing
                && item.RevokedAtUtc == null && item.ExpiresAtUtc != null).ToListAsync(ct))
            {
                earlier.RevokedAtUtc = now;
                earlier.Revision++;
            }
        }
    }
}
