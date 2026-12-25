using System.Globalization;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Calendar.ScheduleEvent;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Modules.Lists.Contracts;
using Microsoft.EntityFrameworkCore;
using static DomusMind.Application.Features.Chats.Telegram.TelegramFamilyIntent;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed partial class TelegramShoppingActions
{
    private const string FamilyProducer = "DomusMind";

    public Task<bool> IsLiveFamilyPromptAsync(Guid origin, CancellationToken ct) =>
        db.Set<TelegramShoppingProposal>().AnyAsync(row => row.OriginExecutionId == origin && row.IsFamilyAction
            && row.DecisionExecutionId == null && row.ExpiresAtUtc > clock.GetUtcNow().UtcDateTime && row.Ciphertext != null, ct);

    private async Task<TelegramProducedAnswer?> ProduceFamilyActionAsync(TelegramExecutionRecord execution,
        AuthorizedTelegramShopping proof, string original, CancellationToken ct)
    {
        if (familyActions?.Available != true) return null;
        if (execution.IsFamilyPolicyRequest && !proof.ActorIsManager)
            return FamilyReply("Para activar estas acciones, una persona gestora del hogar debe escribir al bot en este grupo.");
        if (execution.IsFamilyPolicyRequest && TelegramFamilyActionPlanning.PolicyDecision(original, proof.Pairing.BotUsername) is { } approval)
            return await DecideAsync(execution, proof, approval, false, ct);
        if (owl is not null && execution.FamilyPromptId is { } owlReply && await IsOwlShoppingResultAsync(owlReply, ct))
            return await ProduceOwlAsync(execution, proof, original.Trim(), execution.SourceSentAtUtc, owlReply, ct);
        var replyContext = execution.FamilyPromptId is { } origin
            ? await RecentShoppingListAsync(execution, origin, ct) : null;
        if (execution.FamilyPromptId is { } promptId && replyContext is null)
            return await ResolvePromptAsync(execution, proof, original, promptId, ct);
        if (TelegramFamilyActionPlanning.Decision(original, proof.Pairing.BotUsername) is { } decision)
            return await DecideAsync(execution, proof, decision.Code, decision.Cancel, ct);

        var question = TelegramQuestion.Parse(original, TimeZoneInfo.Utc, clock.GetUtcNow());
        var owlShopping = owl is not null && (question.PendingShopping
            || TelegramFamilyActionPlanning.IsShoppingResume(original, proof.Pairing.BotUsername));
        if (replyContext is null && !owlShopping && !TelegramFamilyActionPlanning.CanPlan(original, proof.Pairing.BotUsername, question))
            return null;
        var text = replyContext is null ? original[(proof.Pairing.BotUsername.Length + 2)..].Trim() : original.Trim();
        if (text.Length > 420 || text.Any(char.IsControl)) return null;
        var askedAt = execution.SourceSentAtUtc;
        if (owl is not null && replyContext is null)
            return await ProduceOwlAsync(execution, proof, text, askedAt, null, ct);
        var context = replyContext ?? await RecentShoppingListAsync(execution, null, ct);
        var intent = await familyActions.PlanAsync(proof, execution.Id, text, askedAt, ct,
            shoppingOnly: replyContext is not null, hasCurrentShoppingList: context is not null);
        var current = await authority.CurrentAsync(execution, true, ct);
        if (current is null || current.Pairing.Revision != proof.Pairing.Revision) return null;

        if (intent is AddShoppingProducts or PurchaseShoppingProducts)
            return await PlanShoppingAsync(execution, proof, intent, text, context, ct);
        if (intent is Clarify { Reason: "missing_list" })
            return await AskForShoppingListAsync(execution, proof, text, ct);

        if (intent is ClarifyTime times && TelegramFamilyActionPlanning.ReplaceAmbiguousHour(text, times.First, times.Second, times.First) is not null)
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            current = await LockAndCheckAsync(execution, proof, ct);
            if (current is null) return null;
            var pending = new AgendaTimePrompt(text, askedAt, times.First, times.Second);
            var (_, expires) = await RecordOfferAsync(tx, execution, current, Guid.Empty, new(Clarification: pending), ct);
            var first = TelegramFamilyActionPlanning.FormatClock(times.First);
            var second = TelegramFamilyActionPlanning.FormatClock(times.Second);
            return FamilyReply($"¿A las {first} o a las {second}? Puedes elegir aquí o responder con la hora.",
                expires: expires, isTimePrompt: true,
                buttons: [Option(execution, first, first), Option(execution, second, second), Option(execution, "Cancelar", "x")]);
        }

        var body = intent switch
        {
            CreateShoppingList { Name: { } title } when ValidName(title.Trim(), ListLimits.NameMaxLength) => new ProposalBody(ListName: title.Trim()),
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

    private async Task<TelegramProducedAnswer?> ResolvePromptAsync(TelegramExecutionRecord execution,
        AuthorizedTelegramShopping proof, string text, Guid promptId, CancellationToken ct)
    {
        var snapshot = await db.Set<TelegramShoppingProposal>().AsNoTracking()
            .SingleOrDefaultAsync(row => row.OriginExecutionId == promptId, ct);
        if (snapshot is null || !snapshot.BelongsTo(execution, proof.Binding)
            || snapshot.DecisionExecutionId is not null || snapshot.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime)
            return null;
        if (ReadOffer(snapshot) is not { } offer) return null;
        var reply = text.Trim().ToLowerInvariant();
        if (reply is "cancelar" or "cancela")
            return await DecideAsync(execution, proof, null, true, ct, promptId);
        if (offer.Choice is not null)
            return await ResolveShoppingChoiceAsync(execution, proof, snapshot, offer, reply, ct);
        if (offer.Clarification is not { } pending)
            return reply is "sí" or "si"
                ? await DecideAsync(execution, proof, null, false, ct, promptId)
                : FamilyReply("¿Lo confirmas o lo cancelo? Responde al mensaje de la propuesta.");
        if (!TelegramFamilyActionPlanning.TryClockReply(reply, out var selected))
            return FamilyReply("¿A qué hora? Responde al mensaje de la pregunta con la hora completa.");

        var completed = TelegramFamilyActionPlanning.ReplaceAmbiguousHour(pending.Text, pending.First, pending.Second, selected);
        if (completed is null)
            return FamilyReply("Si quieres otra hora, vuelve a enviar la petición completa con la hora.");

        if (pending.UseOwl && owl is not null)
            return await ProduceOwlAsync(execution, proof, completed, pending.SentAtUtc, null, ct, previousId: snapshot.Id, agendaOnly: true);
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
        var (_, expires) = await RecordOfferAsync(tx, execution, current, Guid.Empty,
            body with { ApprovesPolicy = execution.IsFamilyPolicyRequest,
                DisclosureRevision = execution.IsFamilyPolicyRequest ? TelegramShoppingAuthority.CurrentFamilyActionDisclosure : null },
            ct, previousPrompt);
        var proposal = body.Agenda is { } plan ? $"¿Añado «{SingleLine(plan.Title)}» a tu Agenda {When(plan.Date, plan.Time)}?"
            : $"¿Creo la lista de compra «{SingleLine(body.ListName!)}»?";
        var verb = body.Agenda is { } eventPlan ? "Añadir " + ButtonTitle(eventPlan.Title) : "Crear lista";
        if (execution.IsFamilyPolicyRequest)
        {
            proposal += "\nAl activar las acciones, los miembros vinculados podrán crear listas de compra, añadir productos, marcarlos como comprados y añadir planes para sí mismos. Cada acción requiere confirmación.";
            verb = body.Agenda is null ? "Activar y crear" : "Activar y añadir";
        }
        return FamilyReply(proposal, expires: expires,
            buttons: [Option(execution, verb, "y"), Option(execution, "Cancelar", "x")]);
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
        return FamilyReply($"Añadí «{SingleLine(title)}» a tu Agenda {When(date, time)}.",
            agendaEvidence: new(id, date, time, title), buttons: OpenLink("Abrir Agenda", link));
    }

    private TelegramProducedAnswer ListCreated(Guid id, string? name) =>
        FamilyReply(name is null ? "He creado la lista de compra." : $"He creado la lista de compra «{SingleLine(name)}».",
            evidence: [new(id, name)], buttons: OpenLink("Abrir lista", ListUrl(id)));

    private static TelegramInlineButton Option(TelegramExecutionRecord execution, string text, string choice) =>
        new(text, CallbackData: $"fa:{execution.Id:N}{choice}");

    private static TelegramInlineButton[]? OpenLink(string label, string? url) =>
        url is null ? null : [new(label, Url: url)];

    private static string ButtonTitle(string title)
    {
        var line = SingleLine(title);
        var length = new StringInfo(line).LengthInTextElements;
        return length <= 27 ? line : new StringInfo(line).SubstringByTextElements(0, 27) + "…";
    }

    private static TelegramProducedAnswer Conflict(CreateSelfAgendaEvent agenda) =>
        FamilyReply($"Ya tienes un plan con horario {When(agenda.Date, agenda.Time)}. No he creado otro. Indica otra hora.");

    private static string When(DateOnly date, TimeOnly time) =>
        $"el {date.ToString("d 'de' MMMM 'de' yyyy", CultureInfo.GetCultureInfo("es-ES"))} a las {TelegramFamilyActionPlanning.FormatClock(time)}";

    private static bool ValidName(string text, int limit) => text.Length > 0 && text.Length <= limit
        && !text.Any(c => char.IsControl(c) || c is '\u2028' or '\u2029');

    private static TelegramProducedAnswer FamilyReply(string text, DateTime? expires = null, bool isTimePrompt = false,
        TelegramAgendaActionEvidence? agendaEvidence = null, IReadOnlyList<TelegramShoppingEvidence>? evidence = null,
        IReadOnlyList<TelegramInlineButton>? buttons = null) =>
        new([text], FamilyProducer, ShoppingEvidence: evidence, OfferExpiresAtUtc: expires,
            IsFamilyTimePrompt: isTimePrompt, AgendaActionEvidence: agendaEvidence, Buttons: buttons);
}
