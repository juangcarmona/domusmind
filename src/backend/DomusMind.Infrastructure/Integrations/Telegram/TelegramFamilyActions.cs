using System.Globalization;
using System.Text.Json;
using DomusMind.Application.Features.Calendar.ScheduleEvent;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists.ValueObjects;
using Microsoft.EntityFrameworkCore;
using static DomusMind.Application.Features.Chats.Telegram.TelegramFamilyIntent;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed partial class TelegramShoppingActions
{
    private const string FamilyProducer = "DomusMind";

    private async Task<TelegramProducedAnswer?> ProduceFamilyActionAsync(TelegramExecutionRecord execution,
        AuthorizedTelegramShopping proof, string original, CancellationToken ct)
    {
        if (familyActions?.Available != true) return null;
        if (execution.IsFamilyPolicyRequest && !proof.ActorIsManager)
            return FamilyReply("Para activar estas acciones, una persona gestora del hogar debe escribir al bot en este grupo.");
        if (execution.IsFamilyPolicyRequest && TelegramFamilyActionPlanning.PolicyDecision(original, proof.Pairing.BotUsername) is { } approval)
            return await DecideAsync(execution, proof, approval, false, ct);
        if (execution.FamilyTimePromptId is { } promptId)
            return await ContinueAgendaAsync(execution, proof, original, promptId, ct);
        if (TelegramFamilyActionPlanning.Decision(original, proof.Pairing.BotUsername) is { } decision)
            return await DecideAsync(execution, proof, decision.Code, decision.Cancel, ct);

        var question = TelegramQuestion.Parse(original, TimeZoneInfo.Utc, clock.GetUtcNow());
        if (!TelegramFamilyActionPlanning.CanPlan(original, proof.Pairing.BotUsername, question)) return null;
        var text = original[(proof.Pairing.BotUsername.Length + 2)..].Trim();
        var askedAt = execution.SourceSentAtUtc;
        var intent = await familyActions.PlanAsync(proof, execution.Id, text, askedAt, ct);
        var current = await authority.CurrentAsync(execution, true, ct);
        if (current is null || current.Pairing.Revision != proof.Pairing.Revision) return null;

        if (intent is ClarifyTime times && TelegramFamilyActionPlanning.ReplaceAmbiguousHour(text, times.First, times.Second, times.First) is not null)
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            current = await LockAndCheckAsync(execution, proof, ct);
            if (current is null) return null;
            var pending = new AgendaTimePrompt(text, askedAt, times.First, times.Second);
            var (_, expires) = await RecordOfferAsync(tx, execution, current, Guid.Empty, new(Clarification: pending), ct);
            return FamilyReply(TelegramFamilyActionPlanning.Explain(intent) + " Responde a este mensaje con la hora completa.",
                expires: expires, isTimePrompt: true);
        }

        var body = intent switch
        {
            CreateShoppingList { Name: { } title } when ValidName(title.Trim(), ListName.MaxLength) => new ProposalBody(ListName: title.Trim()),
            CreateSelfAgendaEvent agenda => new ProposalBody(Agenda: agenda with { Title = agenda.Title.Trim() }),
            _ => null,
        };
        if (body is null)
            return FamilyReply(intent is CreateShoppingList ? "Indica un nombre válido para la lista de compra."
                : TelegramFamilyActionPlanning.Explain(intent));

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        current = await LockAndCheckAsync(execution, proof, ct);
        return current is null ? null : await OfferFamilyAsync(transaction, execution, current, body, ct);
    }

    private async Task<TelegramProducedAnswer?> ContinueAgendaAsync(TelegramExecutionRecord execution,
        AuthorizedTelegramShopping proof, string text, Guid promptId, CancellationToken ct)
    {
        if (!TelegramFamilyActionPlanning.TryClockReply(text, out var selected)) return null;
        var snapshot = await db.Set<TelegramShoppingProposal>().AsNoTracking()
            .SingleOrDefaultAsync(row => row.OriginExecutionId == promptId, ct);
        if (snapshot is null || !snapshot.BelongsTo(execution, proof.Binding)) return null;
        if (snapshot.DecisionExecutionId is not null || snapshot.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime)
            return FamilyReply("La aclaración ya no está disponible. Si todavía lo necesitas, envía la petición completa.");
        if (ReadOffer(snapshot)?.Clarification is not { } pending) return null;
        var completed = TelegramFamilyActionPlanning.ReplaceAmbiguousHour(pending.Text, pending.First, pending.Second, selected);
        if (completed is null)
            return FamilyReply("Si quieres otra hora, vuelve a enviar la petición completa con la hora.");

        var intent = await familyActions!.PlanAsync(proof, execution.Id, completed, pending.SentAtUtc, ct, continuing: true);
        var current = await authority.CurrentAsync(execution, true, ct);
        if (current is null || current.Pairing.Revision != proof.Pairing.Revision) return null;
        if (intent is not CreateSelfAgendaEvent agenda || agenda.Time != selected)
            return FamilyReply(TelegramFamilyActionPlanning.Explain(intent));

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        current = await LockAndCheckAsync(execution, proof, ct);
        if (current is null) return null;
        var stored = await db.Set<TelegramShoppingProposal>().SingleOrDefaultAsync(row => row.Id == snapshot.Id, ct);
        if (stored is null || !stored.BelongsTo(execution, current.Binding)) return null;
        if (stored.DecisionExecutionId is not null || stored.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime)
            return FamilyReply("La aclaración ya no está disponible. Si todavía lo necesitas, envía la petición completa.");
        return await OfferFamilyAsync(tx, execution, current, new(Agenda: agenda with { Title = agenda.Title.Trim() }), ct, stored);
    }

    private async Task<TelegramProducedAnswer> OfferFamilyAsync(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction tx,
        TelegramExecutionRecord execution, AuthorizedTelegramShopping current, ProposalBody body, CancellationToken ct,
        TelegramShoppingProposal? previousPrompt = null)
    {
        if (execution.IsFamilyPolicyRequest && !current.ActorIsManager)
            return FamilyReply("Solo una persona gestora del hogar puede activar estas acciones.");
        if (body.Agenda is { } agenda && await familyActions!.OverlapsAsync(current, agenda, ct))
            return Conflict(agenda);
        if (previousPrompt is not null && previousPrompt.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime)
            return FamilyReply("La aclaración caducó. Envía la petición completa con la hora.");
        var (code, expires) = await RecordOfferAsync(tx, execution, current, Guid.Empty,
            body with { ApprovesPolicy = execution.IsFamilyPolicyRequest }, ct, previousPrompt);
        var proposal = body.Agenda is { } plan ? $"¿Añado «{SingleLine(plan.Title)}» a tu Agenda {When(plan.Date, plan.Time)}?"
            : $"¿Creo la lista de compra «{SingleLine(body.ListName!)}»?";
        if (execution.IsFamilyPolicyRequest)
            return FamilyReply(proposal + "\nSi confirmas, también autorizas a los miembros vinculados a crear listas de la compra y añadir planes para sí mismos. "
                + "Herd interpreta las peticiones y cada miembro confirma sus propias acciones. "
                + "Tienes 10 minutos para autorizar el grupo y realizar esta acción. Envía este comando:\n"
                + $"@{current.Pairing.BotUsername} activa acciones {code}",
                expires: expires);
        return FamilyReply(proposal + $"\nDurante 10 minutos puedes responder: @{current.Pairing.BotUsername} confirma acción {code}\n"
            + $"Para cancelarla: @{current.Pairing.BotUsername} cancela acción {code}", expires: expires);
    }

    private async Task<TelegramProducedAnswer> CreateAgendaAsync(TelegramExecutionRecord execution, AuthorizedTelegramShopping current,
        TelegramShoppingProposal proposal, CreateSelfAgendaEvent agenda, CancellationToken ct)
    {
        if (await familyActions!.OverlapsAsync(current, agenda, ct)) return Conflict(agenda);
        var response = await commands.Dispatch(new ScheduleEventCommand(agenda.Title, execution.FamilyId,
            agenda.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), TelegramFamilyActionPlanning.FormatClock(agenda.Time),
            null, null, null, null, [current.Binding.PersonId], null, current.Binding.UserId), ct);
        proposal.CreatedPlanId = response.CalendarEventId;
        return AgendaCreated(response.CalendarEventId, agenda.Date, agenda.Time, response.Title);
    }

    private async Task<TelegramProducedAnswer?> RecoverAgendaAsync(TelegramShoppingProposal proposal, CancellationToken ct)
    {
        var id = CalendarEventId.From(proposal.CreatedPlanId!.Value);
        var family = FamilyId.From(proposal.FamilyId);
        var plan = await db.Set<CalendarEvent>().AsNoTracking().SingleOrDefaultAsync(item => item.Id == id && item.FamilyId == family
            && item.Status == EventStatus.Scheduled, ct);
        return plan is { Time.Time: { } time } ? AgendaCreated(id.Value, plan.Time.Date, time, plan.Title.Value) : null;
    }

    public async Task<bool> IsAgendaEvidenceCurrentAsync(TelegramExecutionRecord execution, TelegramAgendaActionEvidence? evidence, CancellationToken ct)
    {
        if (evidence is null) return true;
        if (!execution.IsFamilyAction || execution.BindingId is not { } bindingId) return false;
        var actor = await db.Set<TelegramIdentityBindingRecord>().AsNoTracking().Where(binding => binding.Id == bindingId
            && binding.Revision == execution.BindingRevision && binding.RevokedAtUtc == null)
            .Select(binding => (Guid?)binding.PersonId).SingleOrDefaultAsync(ct);
        var id = CalendarEventId.From(evidence.PlanId);
        var family = FamilyId.From(execution.FamilyId);
        var plan = await db.Set<CalendarEvent>().AsNoTracking().SingleOrDefaultAsync(item => item.Id == id
            && item.FamilyId == family && item.Status == EventStatus.Scheduled, ct);
        return actor is { } person && plan is not null && plan.ParticipantIds.Contains(MemberId.From(person))
            && plan.Time.Kind == Domain.Calendar.ValueObjects.EventTimeKind.Moment
            && plan.Title.Value == evidence.Title && plan.Time.Date == evidence.Date && plan.Time.Time == evidence.Time;
    }

    private TelegramProducedAnswer AgendaCreated(Guid id, DateOnly date, TimeOnly time, string title)
    {
        var link = links.InboxCaptureUrl is { } url ? new Uri(new Uri(url),
            FormattableString.Invariant($"agenda?date={date:yyyy-MM-dd}")).AbsoluteUri : null;
        var text = $"Añadí «{SingleLine(title)}» a tu Agenda {When(date, time)}."
            + (link is null ? "" : "\nAbrir Agenda: " + link);
        return FamilyReply(text, agendaEvidence: new(id, date, time, title));
    }

    private static TelegramProducedAnswer Conflict(CreateSelfAgendaEvent agenda) =>
        FamilyReply($"Ya tienes un plan con horario {When(agenda.Date, agenda.Time)}. No he creado otro. Indica otra hora.");

    private static string When(DateOnly date, TimeOnly time) =>
        $"el {date.ToString("d 'de' MMMM 'de' yyyy", CultureInfo.GetCultureInfo("es-ES"))} a las {TelegramFamilyActionPlanning.FormatClock(time)}";

    private static bool ValidName(string text, int limit) => text.Length > 0 && text.Length <= limit
        && !text.Any(c => char.IsControl(c) || c is '\u2028' or '\u2029');

    private static TelegramProducedAnswer FamilyReply(string text, DateTime? expires = null, bool isTimePrompt = false,
        TelegramAgendaActionEvidence? agendaEvidence = null) =>
        new(TelegramAnswerText.Parts(FamilyProducer, text), FamilyProducer, OfferExpiresAtUtc: expires,
            IsFamilyTimePrompt: isTimePrompt, AgendaActionEvidence: agendaEvidence);
}
