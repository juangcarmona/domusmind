using DomusMind.Modules.Documents.Contracts;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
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
    public bool Available => Enabled && (composer?.IsAvailable ?? herd is not null);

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

        return Regex.IsMatch(normalized, @"\bque (?:comen|comemos|comieron|comimos|comeran|comeremos|van a comer|vamos a comer|hay de comer)\b")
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
        ResolvedDocumentQuestionText resolved = new(question);
        if (compose)
        {
            try
            {
                resolved = await search.ResolveDatesAsync(scope.FamilyId, question, "es",
                    new DateTimeOffset(DateTime.SpecifyKind(execution.SourceSentAtUtc, DateTimeKind.Utc)), ct);
                question = resolved.Text;
            }
            catch (DocumentException error) when (error.Code == "document_question_date_required")
            {
                return Reply("Indica una fecha concreta. Para usar fechas relativas como «ayer», «hoy» o «mañana», el hogar necesita una zona horaria configurada.", AnswerProducer);
            }
        }
        if (compose && !Available) return AnswerUnavailable();

        IReadOnlyList<GroupDocumentPassage> passages;
        try
        {
            if (!storage.IsAvailable) throw new DocumentException(503, "document_index_unavailable");
            passages = await search.SearchAsync(question, scope,
                token => CurrentScopeAsync(execution, token), ct);
        }
        catch (DocumentException error) when (error.Status is 413 or 422 or 503)
        {
            return compose ? AnswerUnavailable() : Reply(
                "La búsqueda de contenido no está disponible. Puedes abrir Documentos en DomusMind.", Producer);
        }
        if (passages.Count == 0)
        {
            var current = await CurrentScopeAsync(execution, ct);
            if (current is null || !current.Roster.ToHashSet().SetEquals(scope.Roster)
                || current.IncludeFamilyKnowledge != scope.IncludeFamilyKnowledge
                || compose && !await ConsentIsCurrentAsync(execution, ct)) return null;
            var status = await search.GetIndexStatusAsync(current, ct);
            var text = status switch
            {
                GroupDocumentIndexStatus.Pending => "Hay documentos compartidos cuya búsqueda de contenido aún está en preparación. Puedes abrirlos en DomusMind mientras tanto.",
                GroupDocumentIndexStatus.Unavailable => "La búsqueda de contenido de algunos documentos compartidos no está disponible. Puedes abrirlos en DomusMind.",
                GroupDocumentIndexStatus.Partial => "DomusMind solo pudo leer parte de los documentos compartidos. Puedes abrir los originales en DomusMind.",
                GroupDocumentIndexStatus.NoExtractableText => "Hay documentos compartidos sin texto extraíble. Puedes abrir los originales en DomusMind.",
                _ => compose ? AbsenceText(resolved.DateLabel)
                    : "No encontré contenido en los documentos que se pueden consultar en este grupo.",
            };
            return Reply(text, compose ? AnswerProducer : Producer);
        }

        if (compose)
            return await ComposeAsync(execution, scope, question, passages, resolved.DateLabel, ct);

        return Reply(FormatCitations("Encontré estos pasajes en los documentos compartidos.", passages.Select(hit => hit.Passage)),
            Producer, passages.Select(hit => hit.Evidence).Distinct().ToArray());
    }

    private async Task<TelegramProducedAnswer?> ComposeAsync(TelegramExecutionRecord execution, GroupDocumentSearchScope initial,
        string question, IReadOnlyList<GroupDocumentPassage> passages, string? dateLabel, CancellationToken ct)
    {
        var revisions = passages.Select(hit => hit.Evidence).Distinct().ToArray();
        if (!await CanComposeAsync()) return null;

        try
        {
            var evidence = search.PrepareEvidence(passages);
            DocumentAnswerDraft? answer;
            if (composer is not null)
                answer = await composer.ComposeAsync(question, "es", evidence.Excerpts, ct);
            else
            {
                var response = await herd!.AnswerAsync(new(initial.FamilyId, initial.PairingId, question, "es",
                    evidence.Excerpts.Select(item => new HerdDocumentEvidence(item.Id, item.Text)).ToArray(),
                    HerdDocumentAudienceKind.TelegramGroup), ct);
                answer = response is null ? null : new DocumentAnswerDraft(response.Status,
                    response.Quotes.Select(quote => quote is null ? null : new DocumentAnswerQuote(quote.EvidenceId, quote.Text)).ToArray());
            }
            if (!await CanComposeAsync()) return null;
            var result = evidence.Resolve(answer);
            if (result.Status != "answered")
                return Reply(AbsenceText(dateLabel), AnswerProducer, evidence.Revisions);

            var heading = dateLabel is null ? "Según los documentos compartidos:"
                : $"Fechas consultadas: {dateLabel}\nSegún los documentos compartidos:";
            if (Regex.IsMatch(question, @"\b(?:men[uú]|horario|comedor|comen|comieron|comer[aá]n|van a comer)\b",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                heading += "\nEsto es lo previsto en el menú o el horario.";
            return Reply(FormatCitations(heading, result.Quotes), AnswerProducer, evidence.Revisions);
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
                await search.IsEvidenceCurrentAsync(current, revisions, ct) &&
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
        Reply("La respuesta sobre documentos no está disponible. Puedes abrir Documentos en DomusMind.", AnswerProducer, evidence);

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
