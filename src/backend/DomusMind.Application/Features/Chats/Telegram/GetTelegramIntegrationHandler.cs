using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class GetTelegramIntegrationHandler(IDomusMindDbContext db, TelegramAccess access,
    ITelegramBotApi bot, TimeProvider clock, ITelegramShoppingActions? shopping = null,
    TelegramGroupDocumentAnswers? documents = null, TelegramFamilyActionPlanning? familyActions = null)
    : IQueryHandler<GetTelegramIntegrationQuery, TelegramIntegrationStatus>
{
    public async Task<TelegramIntegrationStatus> Handle(GetTelegramIntegrationQuery query, CancellationToken ct)
    {
        var person = await access.RequireMemberAsync(query.FamilyId, query.UserId, ct);
        var pairing = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleOrDefaultAsync(
            x => x.FamilyId == query.FamilyId && x.State != "Revoked", ct);
        if (pairing is null) return new(bot.Enabled, person.IsManager, null, [], null);
        var bindings = await db.Set<TelegramIdentityBindingRecord>().AsNoTracking()
            .Where(x => x.PairingId == pairing.Id && x.RevokedAtUtc == null
                && (person.IsManager || x.UserId == query.UserId)).ToListAsync(ct);
        var now = clock.GetUtcNow().UtcDateTime;
        var challenge = await db.Set<TelegramBindingChallengeRecord>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.PairingId == pairing.Id && x.UserId == query.UserId
                && !x.IsClosed && x.ExpiresAtUtc > now, ct);
        return new(bot.Enabled, person.IsManager, TelegramAccess.Map(pairing), bindings.Select(x =>
            new TelegramBindingModel(x.Id, x.PersonId, TelegramAccess.Number(x.TelegramUserId),
                x.UserId == query.UserId)).ToArray(), challenge is null ? null : new(challenge.Id,
                    challenge.ExpiresAtUtc, challenge.ObservedTelegramUserId is { } id ? TelegramAccess.Number(id) : null))
        {
            ShoppingAction = person.IsManager ? new(bot.Enabled && shopping is not null,
                TelegramShoppingAuthority.ConsentIsCurrent(pairing), pairing.ShoppingConsentRevision) : null,
            FamilyActions = person.IsManager ? new(bot.Enabled && shopping is not null && familyActions?.Available == true,
                TelegramShoppingAuthority.ConsentIsCurrent(pairing, familyAction: true), pairing.FamilyActionConsentRevision,
                TelegramShoppingAuthority.CurrentFamilyActionDisclosure) : null,
            DocumentAnswers = person.IsManager ? new(bot.Enabled && documents?.Available == true,
                TelegramDocumentAnswerConsent.CurrentRevision(pairing) > 0, pairing.DocumentAnswerConsentRevision,
                TelegramDocumentAnswerConsent.CurrentDisclosureRevision, TelegramDocumentAnswerConsent.AllowsFamilyPdfIntake(pairing)) : null,
        };
    }
}
