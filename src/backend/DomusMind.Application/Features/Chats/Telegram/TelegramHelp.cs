using System.Text.Json;
using DomusMind.Application.Abstractions.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public enum TelegramHelpTopic { Commands, PdfCaption }

public sealed class TelegramHelp(IDomusMindDbContext db, TelegramAccess access, TelegramAudiencePolicy audience,
    TelegramDocumentImports? imports = null, TelegramGroupDocumentAnswers? documentSearch = null)
{
    private const string Producer = "DomusMind · Ayuda";

    // Help is the only interactive execution with a binding and neither a grant nor another producer's discriminator.
    public static bool IsExecution(TelegramExecutionRecord row) =>
        row.JobId is null && row.BindingId is not null && row.GrantId == Guid.Empty && row.GrantRevision == 0
        && !row.IsDocumentSearch && !row.IsShoppingAction;

    internal static bool IsCommand(string text, string username)
    {
        var mention = "@" + username;
        return text.Length > mention.Length && text.StartsWith(mention, StringComparison.OrdinalIgnoreCase)
            && char.IsWhiteSpace(text[mention.Length])
            && text.AsSpan(mention.Length).Trim().Equals("ayuda", StringComparison.OrdinalIgnoreCase);
    }

    public async Task<TelegramPairingRecord?> CurrentAsync(TelegramExecutionRecord row, bool checkLiveAudience,
        CancellationToken ct)
    {
        if (!IsExecution(row)) return null;
        var pairing = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleOrDefaultAsync(x =>
            x.Id == row.PairingId && x.FamilyId == row.FamilyId && x.BotId == row.BotId && x.ChatId == row.ChatId
            && x.State == "Verified" && x.Generation == row.PairingGeneration && x.EvidenceEpoch == row.StreamEpoch
            && x.AttestedAtUtc != null, ct);
        if (pairing is null) return null;
        Guid[]? roster;
        try { roster = JsonSerializer.Deserialize<Guid[]>(pairing.AttestedBindingIdsJson); }
        catch (JsonException) { return null; }
        if (roster is not { Length: > 0 and <= 100 } || roster.Distinct().Count() != roster.Length
            || !roster.Contains(row.BindingId!.Value)) return null;

        if (checkLiveAudience)
        {
            var proof = await audience.EvaluateAsync(pairing, roster, ct);
            if (proof.Reason is not null || proof.Epoch != row.StreamEpoch) return null;
        }

        var actor = await db.Set<TelegramIdentityBindingRecord>().AsNoTracking().SingleOrDefaultAsync(x =>
            x.Id == row.BindingId && x.PairingId == pairing.Id && x.FamilyId == pairing.FamilyId && x.BotId == pairing.BotId
            && x.RevokedAtUtc == null && x.Revision == row.BindingRevision, ct);
        if (actor is null) return null;
        try
        {
            var membership = await access.RequireMemberAsync(pairing.FamilyId, actor.UserId, ct);
            if (membership.PersonId != actor.PersonId) return null;
        }
        catch (UnauthorizedAccessException) { return null; }
        return await db.Set<TelegramPairingRecord>().AnyAsync(x => x.Id == pairing.Id && x.Revision == pairing.Revision, ct)
            ? pairing : null;
    }

    public async Task<TelegramProducedAnswer?> ProduceAsync(TelegramExecutionRecord row, string input, CancellationToken ct)
    {
        var pairing = await CurrentAsync(row, true, ct);
        if (pairing is null) return null;
        var bot = "@" + pairing.BotUsername;
        var searchEnabled = documentSearch?.Enabled == true;
        var text = input switch
        {
            nameof(TelegramHelpTopic.Commands) => CommandExamples(bot, searchEnabled),
            nameof(TelegramHelpTopic.PdfCaption) => CaptionExamples(bot, searchEnabled),
            _ => null,
        };
        return text is null ? null : new([text], Producer);
    }

    public async Task<bool> CanDeliverAsync(TelegramExecutionRecord row, TelegramProducedAnswer result, CancellationToken ct) =>
        result.Producer == Producer && await CurrentAsync(row, true, ct) is not null;

    private string CommandExamples(string bot, bool searchEnabled) => string.Join('\n',
        "Menciona al bot en el grupo. Las consultas dependen de lo habilitado y compartido para este grupo.",
        $"Agenda · {bot} ¿Qué toca hoy?",
        $"Compras · {bot} ¿Qué falta por comprar?",
        $"Inventario · {bot} ¿Qué tenemos en el inventario?",
        $"Documentos · {bot} ¿Qué dice el menú?" + (searchEnabled ? "" : " (requiere habilitar la búsqueda en el grupo)."),
        imports?.Enabled == true
            ? $"Para guardar un PDF, usa este pie de foto: {bot} {TelegramPdfCaption.Family} Menú de ejemplo"
            : "El guardado de PDF desde Telegram requiere activación. Puedes subir el original en Documentos de DomusMind.");

    private string CaptionExamples(string bot, bool searchEnabled) => string.Join('\n',
        "Elige cómo guardar el PDF y escribe un título. Vuelve a adjuntarlo en un mensaje nuevo con uno de estos pies de foto.",
        $"\nPara el grupo familiar verificado\n{bot} {TelegramPdfCaption.Family} Menú de ejemplo",
        $"\nSolo para ti en DomusMind\n{bot} {TelegramPdfCaption.Private} Título de ejemplo",
        $"\nCompartir y permitir búsqueda\n{bot} {TelegramPdfCaption.Search} Menú de ejemplo",
        !searchEnabled ? "La tercera opción requiere habilitar la búsqueda de documentos en el grupo." :
            "La búsqueda se aplica a la versión que se guarda con esa opción.",
        imports?.Enabled == true ? "Usa un título propio y sustituye el del ejemplo." :
            "El guardado desde Telegram requiere activación. Mientras tanto, sube el PDF en Documentos de DomusMind.");
}
