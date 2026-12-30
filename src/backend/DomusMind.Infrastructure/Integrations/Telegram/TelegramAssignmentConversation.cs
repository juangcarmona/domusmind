using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed record TelegramAgendaAssignmentRequest(string Prompt, string TimeZone, TelegramRoutineSchedule[] Schedule);
public sealed record AgendaAssignmentReview(string Version, string Prompt, string TimeZone, TelegramRoutineSchedule[] Schedule,
    string Conversation, IReadOnlyList<string> Recipients, IReadOnlyList<RecurringAssignmentSlot> Next);

public sealed class TelegramAssignmentConversation(IRecurringAgendaAssignments assignments, IRecurringAgendaPublication audience,
    IFamilyAgentNames names, TimeProvider clock, TelegramAccess permissions)
{
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web);

    internal async Task<bool> IsManagerAsync(Guid household, Guid? requester, CancellationToken ct)
    {
        if (requester is not { } user) return false;
        try { await permissions.RequireManagerAsync(household, user, ct); return true; }
        catch (UnauthorizedAccessException) { return false; }
    }

    internal async Task<TelegramToolResult?> OfferAsync(TelegramExecutionRecord row, AuthorizedTelegramRead access,
        TelegramAgendaAssignmentRequest? request, CancellationToken ct)
    {
        if (request?.Schedule is not { Length: > 0 and <= 7 } || access.RequesterUserId is not { } user
            || request.Schedule.Any(rule => rule?.Days is not { Length: > 0 and <= 7 })
            || await audience.ReviewScopeAsync(row.FamilyId, user, ct) is not { } scope || !scope.CanUseModel)
            return null;

        var rules = request.Schedule.Select(rule => new RecurringScheduleRule(rule.Days.Select(day => (DayOfWeek)day).ToArray(), rule.AtLocal)).ToArray();
        if (await assignments.ProposeAsync(new(row.Id, row.FamilyId, user, row.PairingId, request.Prompt, request.TimeZone, rules), scope, ct) is not { } next)
            return null;

        var review = new AgendaAssignmentReview(scope.Version, request.Prompt, request.TimeZone, request.Schedule,
            scope.Conversation, scope.Recipients, next);
        return new("The Agenda assignment is ready to review. It starts only after the requester confirms.",
            new TelegramToolEvidence("assignment-preview", JsonSerializer.SerializeToElement(review, Wire)));
    }

    internal async Task<bool> IsCurrentAsync(TelegramExecutionRecord row, AuthorizedTelegramRead access, string version, CancellationToken ct) =>
        access.RequesterUserId is { } user && await audience.ReviewScopeAsync(row.FamilyId, user, ct) is { } scope
        && scope.PairingId == row.PairingId && version == scope.Version;

    internal async Task<TelegramProducedAnswer?> RenderAsync(TelegramExecutionRecord row, TelegramToolEvidence evidence, CancellationToken ct)
    {
        if (evidence.Data.Deserialize<AgendaAssignmentReview>(Wire) is not { } review) return null;
        var agent = await names.FindAsync(row.FamilyId, "owl", ct) ?? "Owl";
        var culture = System.Globalization.CultureInfo.GetCultureInfo("es");
        var schedule = string.Join("\n", review.Schedule.Select(rule =>
            $"{string.Join(", ", rule.Days.Select(day => culture.DateTimeFormat.GetDayName((DayOfWeek)day)))} · {rule.AtLocal}"));
        var zone = TimeZoneInfo.FindSystemTimeZoneById(review.TimeZone);
        var next = string.Join(", ", review.Next.Where(slot => slot.DueAt.HasValue)
            .Select(slot => TimeZoneInfo.ConvertTime(slot.DueAt!.Value, zone).ToString("dd/MM HH:mm", culture)));
        var body = $"Encargo de Agenda\n{schedule} · {review.TimeZone}\nPróximas fechas: {next}\nGrupo: {review.Conversation}\n"
            + $"Destinatarios: {string.Join(", ", review.Recipients)}\nFuente: Agenda compartida y disponibilidad autorizada por persona.\n\n"
            + review.Prompt + "\n\nConfirma una vez para activar las publicaciones.";
        var parts = TelegramAnswerText.Parts(agent, body);
        if (parts.Count != 1 || parts[0].Length < body.Length) return null;

        return new(parts, "Owl", OfferExpiresAtUtc: clock.GetUtcNow().UtcDateTime.AddMinutes(15),
            Buttons: [new TelegramInlineButton("Confirmar encargo", CallbackData: $"ra:{row.Id:N}y")],
            ToolEvidence: [evidence]);
    }

    internal async Task<TelegramProducedAnswer> ConfirmAsync(TelegramExecutionRecord row, AuthorizedTelegramRead access,
        Guid origin, CancellationToken ct)
    {
        var confirmed = access.RequesterUserId is { } user && access.Grant.AllowInference
            && await audience.ReviewScopeAsync(row.FamilyId, user, ct) is { } scope && scope.PairingId == row.PairingId
            && await assignments.ConfirmAsync(origin, row.FamilyId, user, scope, ct);
        return new([confirmed ? "Encargo confirmado. Publicaré la Agenda en este grupo a la hora indicada."
            : "El encargo ya se confirmó o sus permisos cambiaron. No he activado otro."], "DomusMind");
    }
}
