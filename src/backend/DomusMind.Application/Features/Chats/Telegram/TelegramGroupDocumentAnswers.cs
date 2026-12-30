using DomusMind.Modules.Documents.Contracts;
using System.Globalization;
using System.Text;
using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Herd;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class TelegramGroupDocumentAnswers(IDomusMindDbContext db, TelegramAudiencePolicy audience,
    IDocumentGroupSearch search, ITelegramPublicLinks links, IDocumentStorage storage, TelegramAccess access,
    IHerdDocumentAnswersClient? herd = null, IDocumentAnswerComposer? composer = null)
{
    internal const string Producer = "DomusMind · Documentos";
    public const string ComposedProducer = "Herd · Documentos";
    public const string NativeComposedProducer = "DomusMind · Respuesta documental";

    public static bool IsComposedProducer(string producer) => producer is ComposedProducer or NativeComposedProducer;

    private string AnswerProducer => composer is null ? ComposedProducer : NativeComposedProducer;
    public bool Enabled => storage.IsEnabled;
    public static long ConsentRevision(TelegramPairingRecord pairing) => TelegramDocumentAnswerConsent.CurrentRevision(pairing);
    public bool Available => Enabled && (composer?.IsAvailable ?? herd is not null);

    private string FormatCitations(string heading, IEnumerable<DocumentContentPassageModel> passages)
    {
        var text = new StringBuilder(heading).AppendLine();
        foreach (var passage in passages)
        {
            var page = passage.StartPage == passage.EndPage ? $"pág. {passage.StartPage}"
                : $"págs. {passage.StartPage}–{passage.EndPage}";
            text.AppendLine().AppendLine($"{TelegramAnswerText.SingleLine(passage.Title)} · {page} · versión {passage.FileRevision}");
            var quote = new StringInfo(TelegramAnswerText.SingleLine(passage.Text));
            text.AppendLine(quote.LengthInTextElements > 450 ? quote.SubstringByTextElements(0, 450) + "…" : quote.String);
            if (links.DocumentUrl(passage.DocumentId) is { } link)
                text.AppendLine(FormattableString.Invariant($"{link}?revision={passage.FileRevision}&page={passage.StartPage}"));
        }
        return text.ToString();
    }

    private TelegramProducedAnswer Reply(string text, string producer, IReadOnlyList<GroupDocumentEvidence>? evidence = null) =>
        new(TelegramAnswerText.Parts(producer, text, DocumentsUrl()), producer, DocumentEvidence: evidence);

    public async Task<TelegramProducedAnswer?> ReadForAgentAsync(TelegramExecutionRecord execution, string query, CancellationToken ct)
    {
        var scope = await CurrentScopeAsync(execution, ct);
        if (scope is null || !await ConsentIsCurrentAsync(execution, ct) || !storage.IsAvailable) return null;
        try
        {
            var passages = await search.SearchAsync(query, scope, token => CurrentScopeAsync(execution, token), ct);
            var revisions = passages.Select(hit => hit.Evidence).Distinct().ToArray();
            if (!await IsCurrentAsync(execution, revisions, ct, composed: true)) return null;
            return Reply(FormatCitations("Shared document results", passages.Select(hit => hit.Passage)), Producer, revisions);
        }
        catch (DocumentException error) when (error.Status is 413 or 422 or 503) { return null; }
    }

    private async Task<bool> ConsentIsCurrentAsync(TelegramExecutionRecord execution, CancellationToken ct)
    {
        if (execution.GrantRevision <= 0) return false;
        var pairings = db.Set<TelegramPairingRecord>().AsNoTracking().Where(pairing =>
            pairing.Id == execution.PairingId && pairing.FamilyId == execution.FamilyId && pairing.State == "Verified" &&
            pairing.Generation == execution.PairingGeneration && pairing.EvidenceEpoch == execution.StreamEpoch &&
            pairing.DocumentAnswerConsentGeneration == pairing.Generation &&
            pairing.DocumentAnswerConsentRevision == execution.GrantRevision &&
            pairing.DocumentAnswerDisclosureRevision == TelegramDocumentAnswerConsent.CurrentDisclosureRevision);
        var authorizer = await pairings.Select(pairing => pairing.DocumentAnswerAuthorizerUserId).SingleOrDefaultAsync(ct);
        if (authorizer is null) return false;
        try { await access.RequireManagerAsync(execution.FamilyId, authorizer.Value, ct); }
        catch (UnauthorizedAccessException) { return false; }
        return await pairings.AnyAsync(pairing => pairing.DocumentAnswerAuthorizerUserId == authorizer, ct);
    }

    public async Task<bool> IsCurrentAsync(TelegramExecutionRecord execution, IReadOnlyList<GroupDocumentEvidence>? evidence,
        CancellationToken ct, bool composed = false)
    {
        var scope = await CurrentScopeAsync(execution, ct);
        return scope is not null && (evidence is null || evidence.Count == 0
            || storage.IsAvailable && await search.IsEvidenceCurrentAsync(scope, evidence, ct))
            && (!(composed || execution.GrantRevision > 0) || await ConsentIsCurrentAsync(execution, ct));
    }

    private async Task<GroupDocumentSearchScope?> CurrentScopeAsync(TelegramExecutionRecord execution, CancellationToken ct)
    {
        if (!Enabled || !execution.IsDocumentSearch || execution.BindingId is null || execution.JobId is not null) return null;
        var pairing = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleOrDefaultAsync(item =>
            item.Id == execution.PairingId && item.FamilyId == execution.FamilyId && item.BotId == execution.BotId
            && item.ChatId == execution.ChatId && item.State == "Verified"
            && item.Generation == execution.PairingGeneration && item.EvidenceEpoch == execution.StreamEpoch
            && item.AttestedAtUtc != null, ct);
        if (pairing is null) return null;
        Guid[]? ids;
        try { ids = JsonSerializer.Deserialize<Guid[]>(pairing.AttestedBindingIdsJson); }
        catch (JsonException) { return null; }
        if (ids is not { Length: > 0 and <= 100 } || ids.Distinct().Count() != ids.Length || !ids.Contains(execution.BindingId.Value))
            return null;

        var bindings = await db.Set<TelegramIdentityBindingRecord>().AsNoTracking()
            .Where(binding => ids.Contains(binding.Id) && binding.PairingId == pairing.Id && binding.FamilyId == pairing.FamilyId
                && binding.BotId == pairing.BotId && binding.RevokedAtUtc == null).ToListAsync(ct);
        if (bindings.Count != ids.Length || bindings.Select(binding => binding.PersonId).Distinct().Count() != ids.Length
            || !bindings.Any(binding => binding.Id == execution.BindingId && binding.Revision == execution.BindingRevision))
            return null;
        var (reason, epoch) = await audience.EvaluateAsync(pairing, ids, ct);
        await TelegramDocumentAnswerConsent.RevokeForAudienceChangeAsync(db, pairing, reason, ct);
        return reason is null && epoch == execution.StreamEpoch ? new(pairing.FamilyId, pairing.Id, pairing.Generation,
            bindings.Select(binding => binding.PersonId).ToArray(),
            TelegramDocumentAnswerConsent.AllowsFamilyPdfIntake(pairing) && await ConsentIsCurrentAsync(execution, ct)) : null;
    }

    private string? DocumentsUrl() => links.InboxCaptureUrl is { } url
        ? new Uri(new Uri(url), "documents").AbsoluteUri : null;
}
