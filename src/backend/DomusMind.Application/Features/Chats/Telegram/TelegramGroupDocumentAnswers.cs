using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using DomusMind.Application.Abstractions.Integrations.Herd;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.Documents;
using DomusMind.Contracts.Documents;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class TelegramGroupDocumentAnswers(IDomusMindDbContext db, TelegramAudiencePolicy audience,
    SearchDocumentContent search, ITelegramPublicLinks links, IDocumentStorage storage, TelegramAccess access,
    IHerdDocumentAnswersClient? herd = null)
{
    internal const string Producer = "DomusMind · Documentos";
    public const string ComposedProducer = "Herd · Documentos";
    public bool Enabled => storage.IsEnabled;
    public bool Available => Enabled && herd is not null;

    internal static long ConsentRevision(TelegramPairingRecord pairing) =>
        pairing.State == "Verified" && pairing.DocumentAnswerAuthorizerUserId.HasValue
            && pairing.DocumentAnswerConsentGeneration == pairing.Generation ? pairing.DocumentAnswerConsentRevision : 0;

    public static bool IsExplicitQuestion(string message, bool includeAnswers = false)
    {
        var text = QuestionText(message);
        if (text.Length is < 3 or > 320) return false;
        var normalized = new string(text.ToLowerInvariant().Normalize(NormalizationForm.FormD)
            .Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark).ToArray());
        if (includeAnswers &&
            (Regex.IsMatch(normalized, @"^(?:documentos?|documents?):\s*\S")
                || Regex.IsMatch(normalized, @"\b(que|cual(?:es)?|cuando|donde|como|hasta|what|when|where|which|how)\b") &&
                Regex.IsMatch(normalized, @"\b(boda|invitacion|ceremonia|comedor|almuerzo|wedding|invitation|ceremony|lunch|rsvp)\b")))
            return true;

        return Regex.IsMatch(normalized, @"\b(que comen|que comemos|que hay de comer)\b")
            || Regex.IsMatch(normalized, @"\b(que|cual|cuales|busca|buscar|consulta|dice)\b")
                && Regex.IsMatch(normalized, @"\b(menu|documentos?|contratos?|facturas?)\b");
    }

    private static string QuestionText(string message) =>
        Regex.Replace(message, @"@[\p{L}\p{N}_]{1,32}", "", RegexOptions.CultureInvariant).Trim();

    public async Task<TelegramProducedAnswer?> ProduceAsync(TelegramExecutionRecord execution, string original, CancellationToken ct)
    {
        var scope = await CurrentScopeAsync(execution, ct);
        if (scope is null) return null;
        var question = QuestionText(original);
        var compose = execution.GrantRevision > 0;
        if (compose && !await ConsentIsCurrentAsync(execution, ct)) return null;
        if (!compose && !IsExplicitQuestion(original)) return null;
        ResolvedDocumentQuestion resolved = new(question);
        if (compose)
        {
            try
            {
                resolved = await DocumentQuestionDates.ResolveAsync(db, scope.FamilyId, question, "es",
                    new DateTimeOffset(DateTime.SpecifyKind(execution.SourceSentAtUtc, DateTimeKind.Utc)), ct);
                question = resolved.Text;
            }
            catch (DocumentException error) when (error.Code == "document_question_date_required")
            {
                return Reply("Indica una fecha concreta o configura la zona horaria familiar en DomusMind.", ComposedProducer);
            }
        }
        if (compose && herd is null) return AnswerUnavailable();

        IReadOnlyList<GroupDocumentPassage> passages;
        try
        {
            if (!storage.IsAvailable) throw SearchDocumentContent.Unavailable();
            passages = await search.SearchForGroupAsync(question, scope,
                token => CurrentScopeAsync(execution, token), ct);
        }
        catch (DocumentException error) when (error.Status is 413 or 422 or 503)
        {
            return compose ? AnswerUnavailable() : Reply(
                "La búsqueda de contenido no está disponible. Puedes abrir Documentos en DomusMind.", Producer);
        }
        if (compose)
            return await ComposeAsync(execution, scope, question, passages, resolved.DateLabel, ct);

        if (passages.Count == 0)
            return Reply("No encontré contenido en los documentos que se pueden consultar en este grupo.", Producer);

        return Reply(FormatCitations("Encontré estos pasajes en los documentos compartidos.", passages.Select(hit => hit.Passage)),
            Producer, passages.Select(hit => hit.Evidence).Distinct().ToArray());
    }

    private async Task<TelegramProducedAnswer?> ComposeAsync(TelegramExecutionRecord execution, GroupDocumentSearchScope initial,
        string question, IReadOnlyList<GroupDocumentPassage> passages, string? dateLabel, CancellationToken ct)
    {
        var revisions = passages.Select(hit => hit.Evidence).Distinct().ToArray();
        if (!await CanComposeAsync()) return null;

        if (passages.Count == 0)
            return Reply(AbsenceText(dateLabel), ComposedProducer);

        try
        {
            var evidence = new DocumentAnswerEvidence(passages);
            var answer = await herd!.AnswerAsync(new(initial.FamilyId, initial.PairingId, question, "es",
                evidence.Excerpts, HerdDocumentAudienceKind.TelegramGroup), ct);
            if (!await CanComposeAsync()) return null;
            var result = evidence.Resolve(answer);
            return result.Status == "answered"
                ? Reply(FormatCitations(dateLabel is null ? "Según los documentos compartidos:"
                    : $"Fechas consultadas: {dateLabel}\nSegún los documentos compartidos:", result.Quotes), ComposedProducer, evidence.Revisions)
                : Reply(AbsenceText(dateLabel), ComposedProducer, evidence.Revisions);
        }
        catch (DocumentException error) when (error.Status is 413 or 503)
        {
            return await CanComposeAsync() ? AnswerUnavailable(revisions) : null;
        }

        async Task<bool> CanComposeAsync()
        {
            var current = await CurrentScopeAsync(execution, ct);
            return current is not null &&
                current.Roster.ToHashSet().SetEquals(initial.Roster) &&
                await search.IsGroupEvidenceCurrentAsync(current, revisions, ct) &&
                await ConsentIsCurrentAsync(execution, ct);
        }
    }

    private static string AbsenceText(string? dateLabel) =>
        (dateLabel is null ? "" : $"Fechas consultadas: {dateLabel}\n")
        + "No encontré información suficiente en los documentos compartidos con este grupo.";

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

    private TelegramProducedAnswer AnswerUnavailable(IReadOnlyList<GroupDocumentEvidence>? evidence = null) =>
        Reply("La respuesta sobre documentos no está disponible. Puedes abrir Documentos en DomusMind.", ComposedProducer, evidence);

    private async Task<bool> ConsentIsCurrentAsync(TelegramExecutionRecord execution, CancellationToken ct)
    {
        if (execution.GrantRevision <= 0) return false;
        var pairings = db.Set<TelegramPairingRecord>().AsNoTracking().Where(pairing =>
            pairing.Id == execution.PairingId && pairing.FamilyId == execution.FamilyId && pairing.State == "Verified" &&
            pairing.Generation == execution.PairingGeneration && pairing.EvidenceEpoch == execution.StreamEpoch &&
            pairing.DocumentAnswerConsentGeneration == pairing.Generation &&
            pairing.DocumentAnswerConsentRevision == execution.GrantRevision);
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
            || storage.IsAvailable && await search.IsGroupEvidenceCurrentAsync(scope, evidence, ct))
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
        if (ConsentRevision(pairing) > 0 && reason is
            "audience_changed" or "membership_changed" or "identity_changed" or "roster_invalid" or "destination_changed")
        {
            // A confirmed change must require new consent even if the group later returns to its former roster.
            await db.Set<TelegramPairingRecord>().Where(item => item.Id == pairing.Id && item.Revision == pairing.Revision)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(item => item.DocumentAnswerAuthorizerUserId, (Guid?)null)
                    .SetProperty(item => item.DocumentAnswerConsentGeneration, (long?)null)
                    .SetProperty(item => item.DocumentAnswerConsentRevision, item => item.DocumentAnswerConsentRevision + 1)
                    .SetProperty(item => item.Revision, item => item.Revision + 1), ct);
        }
        return reason is null && epoch == execution.StreamEpoch ? new(pairing.FamilyId, pairing.Id, pairing.Generation,
            bindings.Select(binding => MemberId.From(binding.PersonId)).ToArray()) : null;
    }

    private string? DocumentsUrl() => links.InboxCaptureUrl is { } url
        ? new Uri(new Uri(url), "documents").AbsoluteUri : null;
}
