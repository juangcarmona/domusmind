using DomusMind.Modules.Documents.Contracts;
using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.Documents;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class TelegramDocumentImportRecord
{
    public Guid Id { get; init; }
    public Guid DocumentRequestId { get; init; }
    public Guid ProcessOwnerId { get; init; }
    public Guid? DocumentId { get; set; }
    public Guid FamilyId { get; init; }
    public Guid UserId { get; init; }
    public Guid PersonId { get; init; }
    public Guid PairingId { get; init; }
    public Guid BindingId { get; init; }
    public Guid[] RosterBindingIds { get; init; } = [];
    public long BotId { get; init; }
    public long UpdateId { get; init; }
    public long ChatId { get; init; }
    public long SourceMessageId { get; init; }
    public long Bytes { get; init; }
    public long PairingGeneration { get; init; }
    public long BindingRevision { get; init; }
    public long StreamEpoch { get; init; }
    public bool ShareWithFamily { get; init; }
    public bool AllowGroupSearch { get; init; }
    public long? FamilyKnowledgeConsentRevision { get; init; }
    public DateTime CapturedAtUtc { get; init; }
    public DateTime ExpiresAtUtc { get; init; }
    public DateTime? SaveLeaseUntilUtc { get; set; }
    public int SaveAttempts { get; set; }
    public byte[]? Payload { get; set; }
    public string State { get; set; } = "Pending";
    public string? IndexState { get; set; }
}

public sealed record TelegramImportAuthority(Guid ManagerUserId, IReadOnlyList<TelegramIdentityBindingRecord> Roster,
    Guid? DocumentAuthorizerUserId = null)
{
    public bool SameRoster(TelegramImportAuthority other) =>
        ManagerUserId == other.ManagerUserId && DocumentAuthorizerUserId == other.DocumentAuthorizerUserId
            && Roster.Select(x => (x.Id, x.Revision, x.UserId, x.PersonId))
            .SequenceEqual(other.Roster.Select(x => (x.Id, x.Revision, x.UserId, x.PersonId)));
}

public interface ITelegramDocumentImportFence
{
    Task LockAsync(TelegramDocumentImportRecord intent, TelegramImportAuthority authority, CancellationToken ct);
}

public sealed class TelegramDocumentImports(IDomusMindDbContext db, TelegramAccess access, TelegramAudiencePolicy audience,
    ITelegramStreamEvidence stream, ITelegramDocumentFiles files, ITelegramTransientBodies bodies,
    IDocumentStorage storage, TimeProvider time)
{
    public sealed record Payload(string FileId, string Title);
    private const string Purpose = "document-import";
    private (TelegramPairingRecord Pairing, string? Reason)? _observedAudienceChange;

    public bool Enabled => files.ImportsEnabled && storage.IsEnabled;

    public async Task<TelegramDocumentImportRecord?> AdmitAsync(TelegramOriginalPdf pdf, long botId, long updateId,
        Guid processOwnerId, long epoch, CancellationToken ct)
    {
        if (!Enabled || !storage.IsAvailable) return null;
        var now = time.GetUtcNow().UtcDateTime;
        var expires = pdf.SentAtUtc.AddMinutes(15);
        if (expires <= now || pdf.SentAtUtc > now.AddSeconds(30)) return null;

        var pairing = await db.Set<TelegramPairingRecord>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.BotId == botId && x.ChatId == pdf.ChatId && x.State == "Verified"
                && x.EvidenceEpoch == epoch && x.AttestedAtUtc != null, ct);
        if (pairing is null || AttestedIds(pairing) is not { Length: > 0 and <= 100 } roster) return null;
        if (pdf.ShareWithFamily && !TelegramDocumentAnswerConsent.AllowsFamilyPdfIntake(pairing)) return null;
        var binding = await db.Set<TelegramIdentityBindingRecord>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.PairingId == pairing.Id && x.BotId == botId && x.FamilyId == pairing.FamilyId
                && x.TelegramUserId == pdf.SenderId && x.RevokedAtUtc == null, ct);
        if (binding is null || !roster.Contains(binding.Id)) return null;

        if (await db.Set<TelegramDocumentImportRecord>().AnyAsync(x => x.BotId == botId
            && (x.UpdateId == updateId || x.ChatId == pdf.ChatId && x.SourceMessageId == pdf.MessageId), ct))
            return null;

        var recent = await db.Set<TelegramDocumentImportRecord>().CountAsync(x => x.FamilyId == pairing.FamilyId
            && x.UserId == binding.UserId && x.CapturedAtUtc > now.AddMinutes(-15), ct);
        if (recent >= 10) return null;
        try
        {
            var actor = await access.RequireMemberAsync(pairing.FamilyId, binding.UserId, ct);
            if (actor.PersonId != binding.PersonId) return null;
            if (pdf.ShareWithFamily && pairing.DocumentAnswerAuthorizerUserId is { } authorizer)
                await access.RequireManagerAsync(pairing.FamilyId, authorizer, ct);
        }
        catch (UnauthorizedAccessException) { return null; }

        var intent = new TelegramDocumentImportRecord
        {
            Id = Guid.NewGuid(), DocumentRequestId = Guid.NewGuid(), ProcessOwnerId = processOwnerId,
            FamilyId = pairing.FamilyId, UserId = binding.UserId, PersonId = binding.PersonId,
            PairingId = pairing.Id, BindingId = binding.Id, BotId = botId, ChatId = pdf.ChatId,
            RosterBindingIds = roster, UpdateId = updateId, SourceMessageId = pdf.MessageId, Bytes = pdf.Bytes,
            PairingGeneration = pairing.Generation, BindingRevision = binding.Revision,
            StreamEpoch = epoch, CapturedAtUtc = now, ExpiresAtUtc = expires,
            ShareWithFamily = pdf.ShareWithFamily, AllowGroupSearch = pdf.AllowGroupSearch,
            FamilyKnowledgeConsentRevision = pdf.ShareWithFamily ? pairing.DocumentAnswerConsentRevision : null,
        };
        intent.Payload = bodies.Protect(intent.Id, Purpose, JsonSerializer.Serialize(new Payload(pdf.FileId, pdf.ProposedTitle)), expires);
        db.Set<TelegramDocumentImportRecord>().Add(intent);
        return intent;
    }

    public void Forget(TelegramDocumentImportRecord intent) => bodies.Forget(intent.Id, Purpose);

    public async Task RevokeObservedApprovalAsync(CancellationToken ct)
    {
        if (_observedAudienceChange is not { } change) return;
        await TelegramDocumentAnswerConsent.RevokeForAudienceChangeAsync(db, change.Pairing, change.Reason, ct);
        _observedAudienceChange = null;
    }

    public Payload? Read(TelegramDocumentImportRecord intent)
    {
        var raw = bodies.Read(intent.Id, Purpose, intent.Payload, intent.ExpiresAtUtc);
        if (raw is null) return null;
        try { return JsonSerializer.Deserialize<Payload>(raw); }
        catch (JsonException) { return null; }
    }

    public async Task<TelegramImportAuthority?> AuthorityAsync(TelegramDocumentImportRecord intent, bool checkLiveAudience,
        CancellationToken ct)
    {
        if (!Enabled || intent.ExpiresAtUtc <= time.GetUtcNow().UtcDateTime) return null;
        var pairing = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == intent.PairingId
            && x.BotId == intent.BotId && x.ChatId == intent.ChatId && x.FamilyId == intent.FamilyId && x.State == "Verified"
            && x.Generation == intent.PairingGeneration && x.EvidenceEpoch == intent.StreamEpoch && x.AttestedAtUtc != null, ct);
        if (pairing is null || AttestedIds(pairing) is not { } roster || !roster.SequenceEqual(intent.RosterBindingIds)) return null;
        if (intent.ShareWithFamily && (!TelegramDocumentAnswerConsent.AllowsFamilyPdfIntake(pairing)
            || pairing.DocumentAnswerConsentRevision != intent.FamilyKnowledgeConsentRevision)) return null;
        var authorizer = intent.ShareWithFamily ? pairing.DocumentAnswerAuthorizerUserId : null;
        var bindings = await db.Set<TelegramIdentityBindingRecord>().AsNoTracking().Where(x => x.BotId == intent.BotId
                && x.PairingId == intent.PairingId && x.FamilyId == intent.FamilyId && x.RevokedAtUtc == null
                && roster.Contains(x.Id)).OrderBy(x => x.Id).ToListAsync(ct);
        if (bindings.Count != roster.Length || bindings.Select(x => x.PersonId).Distinct().Count() != roster.Length
            || !bindings.Any(x => x.Id == intent.BindingId && x.UserId == intent.UserId
                && x.PersonId == intent.PersonId && x.Revision == intent.BindingRevision))
            return null;

        if (checkLiveAudience)
        {
            // Reuse closed group verification without pausing this group's other features as an import side effect.
            var (reason, epoch) = await audience.EvaluateAsync(pairing, roster, ct);
            if (intent.ShareWithFamily && TelegramDocumentAnswerConsent.IsDefiniteAudienceChange(reason))
                _observedAudienceChange = (pairing, reason);
            if (reason is not null || epoch != intent.StreamEpoch) return null;
        }
        else
        {
            var evidence = await stream.ReadAsync(intent.BotId, ct);
            if (!evidence.IsContinuous || evidence.Epoch != intent.StreamEpoch) return null;
            try
            {
                await access.RequireManagerAsync(intent.FamilyId, pairing.ManagerUserId, ct);
                foreach (var binding in bindings)
                {
                    if ((await access.RequireMemberAsync(intent.FamilyId, binding.UserId, ct)).PersonId != binding.PersonId)
                        return null;
                }
            }
            catch (UnauthorizedAccessException) { return null; }
        }

        if (authorizer is { } userId)
        {
            try { await access.RequireManagerAsync(intent.FamilyId, userId, ct); }
            catch (UnauthorizedAccessException) { return null; }
            if (!await db.Set<TelegramPairingRecord>().AnyAsync(item => item.Id == pairing.Id
                && item.Revision == pairing.Revision, ct)) return null;
        }
        return new TelegramImportAuthority(pairing.ManagerUserId, bindings, authorizer);
    }

    private static Guid[]? AttestedIds(TelegramPairingRecord pairing)
    {
        try { return JsonSerializer.Deserialize<Guid[]>(pairing.AttestedBindingIdsJson)?.Order().ToArray(); }
        catch (JsonException) { return null; }
    }
}
