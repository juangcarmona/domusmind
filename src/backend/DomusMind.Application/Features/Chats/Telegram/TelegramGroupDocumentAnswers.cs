using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.Documents;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class TelegramGroupDocumentAnswers(IDomusMindDbContext db, TelegramAudiencePolicy audience,
    SearchDocumentContent search, ITelegramPublicLinks links, IDocumentStorage storage)
{
    internal const string Producer = "DomusMind · Documentos";
    public bool Enabled => storage.IsEnabled;

    public static bool IsExplicitQuestion(string message)
    {
        var text = QuestionText(message);
        if (text.Length is < 3 or > 320) return false;
        var normalized = new string(text.ToLowerInvariant().Normalize(NormalizationForm.FormD)
            .Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark).ToArray());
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
        IReadOnlyList<GroupDocumentPassage> passages;
        try
        {
            if (!storage.IsAvailable) throw SearchDocumentContent.Unavailable();
            passages = await search.SearchForGroupAsync(QuestionText(original), scope,
                token => CurrentScopeAsync(execution, token), ct);
        }
        catch (DocumentException error) when (error.Status is 413 or 422 or 503)
        {
            return new(TelegramAnswerText.Parts(Producer,
                "La búsqueda de contenido no está disponible. Puedes abrir Documentos en DomusMind.", DocumentsUrl()), Producer);
        }
        if (passages.Count == 0) return new(TelegramAnswerText.Parts(Producer,
            "No encontré contenido en los documentos que se pueden consultar en este grupo.", DocumentsUrl()), Producer);

        var text = new StringBuilder("Encontré estos pasajes en los documentos compartidos.\n");
        foreach (var hit in passages)
        {
            var passage = hit.Passage;
            var page = passage.StartPage == passage.EndPage ? $"pág. {passage.StartPage}"
                : $"págs. {passage.StartPage}–{passage.EndPage}";
            text.AppendLine().AppendLine($"{TelegramAnswerText.SingleLine(passage.Title)} · {page} · versión {passage.FileRevision}");
            var quote = new StringInfo(TelegramAnswerText.SingleLine(passage.Text));
            text.AppendLine(quote.LengthInTextElements > 450 ? quote.SubstringByTextElements(0, 450) + "…" : quote.String);
            if (links.DocumentUrl(passage.DocumentId) is { } link)
                text.AppendLine(FormattableString.Invariant($"{link}?revision={passage.FileRevision}&page={passage.StartPage}"));
        }
        return new(TelegramAnswerText.Parts(Producer, text.ToString(), DocumentsUrl()), Producer,
            DocumentEvidence: passages.Select(hit => hit.Evidence).Distinct().ToArray());
    }

    public async Task<bool> IsCurrentAsync(TelegramExecutionRecord execution, IReadOnlyList<GroupDocumentEvidence>? evidence,
        CancellationToken ct)
    {
        var scope = await CurrentScopeAsync(execution, ct);
        return scope is not null && (evidence is null || evidence.Count == 0
            || storage.IsAvailable && await search.IsGroupEvidenceCurrentAsync(scope, evidence, ct));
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
        return reason is null && epoch == execution.StreamEpoch ? new(pairing.FamilyId, pairing.Id, pairing.Generation,
            bindings.Select(binding => MemberId.From(binding.PersonId)).ToArray()) : null;
    }

    private string? DocumentsUrl() => links.InboxCaptureUrl is { } url
        ? new Uri(new Uri(url), "documents").AbsoluteUri : null;
}
