using System.Globalization;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Family.Contracts;
using Microsoft.EntityFrameworkCore;
using static DomusMind.Application.Features.Chats.Telegram.TelegramFamilyIntent;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed partial class TelegramShoppingActions
{
    private const string FamilyProducer = "DomusMind";

    /// <summary>True while a button of the message still decides something: an offer without an answer, or a change that can be undone.</summary>
    public Task<bool> AcceptsAsync(Guid origin, string choice, CancellationToken ct) => choice == TelegramFamilyInteraction.Undo
        ? Undoable(origin).AnyAsync(ct)
        : db.Set<TelegramShoppingProposal>().AnyAsync(row => row.OriginExecutionId == origin && row.IsFamilyAction
            && row.DecisionExecutionId == null, ct);

    /// <summary>
    /// Applies a small change at once, with Undo, and shows any other one for confirmation. <paramref name="showFirst"/> is true
    /// when a detail comes from the recent messages of the group: then a small change is shown too.
    /// </summary>
    public Task<TelegramProducedAnswer?> OfferAgentAsync(TelegramExecutionRecord execution, TelegramFamilyIntent intent,
        Guid conversationGrantId, string replacedOfferUnavailable, bool showFirst, CancellationToken ct, Guid? replacesPendingPlan = null) =>
        RecoverAppliedAsync(execution, () => PrepareAsync(execution, intent, conversationGrantId, replacedOfferUnavailable, showFirst, replacesPendingPlan, ct), ct);

    private async Task<TelegramProducedAnswer?> PrepareAsync(TelegramExecutionRecord execution, TelegramFamilyIntent intent,
        Guid conversationGrantId, string replacedOfferUnavailable, bool showFirst, Guid? replacesPendingPlan, CancellationToken ct)
    {
        var proof = await authority.CurrentAsync(execution, true, ct);
        if (proof is null) return null;
        if (intent is AddShoppingProducts or PurchaseShoppingProducts)
            return await PlanShoppingAsync(execution, proof, intent, conversationGrantId, showFirst, ct);

        var body = intent switch
        {
            CreateShoppingList { Name: { } title } when ValidName(title.Trim(), ListLimits.NameMaxLength)
                => new ProposalBody(ListName: title.Trim()),
            CreateSelfAgendaEvent agenda => new ProposalBody(Agenda: agenda),
            _ => null,
        };
        if (body is null) return null;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var current = await LockAndCheckAsync(execution, proof, ct);
        if (current is null) return null;
        if (body.ListName is not null && !showFirst && !execution.IsFamilyPolicyRequest)
            return await ApplyAsync(tx, execution, current, body with { ConversationGrantId = conversationGrantId }, Guid.Empty, null, ct);
        TelegramShoppingProposal? previous = null;
        if (replacesPendingPlan is { } origin && body.Agenda is not null)
        {
            previous = await db.Set<TelegramShoppingProposal>().SingleOrDefaultAsync(x => x.OriginExecutionId == origin
                && x.DecisionExecutionId == null && x.ExpiresAtUtc > clock.GetUtcNow().UtcDateTime, ct);
            if (previous is null || !previous.BelongsTo(execution, current.Binding) || ReadOffer(previous)?.Agenda is null)
                return FamilyReply(replacedOfferUnavailable);
        }
        return await OfferFamilyAsync(tx, execution, current, body with { ConversationGrantId = conversationGrantId }, ct, previous);
    }

    private async Task<TelegramProducedAnswer?> ProduceFamilyActionAsync(TelegramExecutionRecord execution,
        AuthorizedTelegramShopping proof, string choice, CancellationToken ct)
    {
        if (execution.FamilyPromptId is not { } origin) return null;
        if (choice == TelegramFamilyInteraction.Undo) return await UndoAsync(execution, proof, origin, ct);
        if (choice is "accept" or "cancel")
            return await DecideAsync(execution, proof, null, choice == "cancel", ct, origin);
        var snapshot = await db.Set<TelegramShoppingProposal>().AsNoTracking()
            .SingleOrDefaultAsync(row => row.OriginExecutionId == origin, ct);
        if (snapshot is null || !snapshot.BelongsTo(execution, proof.Binding) || snapshot.DecisionExecutionId is not null)
            return null;
        if (snapshot.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime)
            return await DecideAsync(execution, proof, null, true, ct, origin);
        return ReadOffer(snapshot) is { Choice: not null } offer
            ? await RecoverAppliedAsync(execution, () => ResolveShoppingChoiceAsync(execution, proof, snapshot, offer, choice, ct), ct)
            : null;
    }

    private async Task<TelegramProducedAnswer> OfferFamilyAsync(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction tx,
        TelegramExecutionRecord execution, AuthorizedTelegramShopping current, ProposalBody body, CancellationToken ct,
        TelegramShoppingProposal? previousPrompt = null)
    {
        if (execution.IsFamilyPolicyRequest && !current.ActorIsManager)
            return FamilyReply("Solo una persona gestora del hogar puede activar estas acciones.");
        HouseholdMember[] people = [];
        CalendarPlanRecord[] overlaps = [];
        if (body.Agenda is { } agenda)
        {
            var resolved = await ResolveParticipantsAsync(current, agenda, ct);
            if (resolved.Feedback is { } feedback) return feedback;
            people = resolved.People;
            body = body with { ParticipantIds = people.Select(person => person.Id).ToArray() };
            overlaps = await OverlapsAsync(execution.FamilyId, people, agenda, ct);
        }
        if (previousPrompt is not null && previousPrompt.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime)
            return FamilyReply("La aclaración caducó. Envía la petición completa con la hora.");
        var (_, expires) = await RecordOfferAsync(tx, execution, current, Guid.Empty,
            body with { ApprovesPolicy = execution.IsFamilyPolicyRequest, ShownOverlaps = [.. overlaps.Select(plan => plan.Id)],
                DisclosureRevision = execution.IsFamilyPolicyRequest ? TelegramShoppingAuthority.CurrentFamilyActionDisclosure : null },
            ct, previousPrompt);
        var proposal = body.Agenda is { } plan ? PlanQuestion(plan, people, overlaps, current.Binding.PersonId)
            : $"¿Creo la lista de compra «{SingleLine(body.ListName!)}»?";
        var verb = body.Agenda is { } eventPlan ? "Añadir " + ButtonTitle(eventPlan.Title) : "Crear lista";
        if (execution.IsFamilyPolicyRequest)
        {
            proposal += "\nAl activar las acciones, los miembros vinculados podrán crear listas de compra, añadir productos, quitarlos, marcarlos como comprados y añadir planes. Los adultos pueden planificar para cualquiera y los niños solo para sí mismos. La compra se cambia al momento y se puede deshacer; un plan se confirma antes.";
            verb = body.Agenda is null ? "Activar y crear" : "Activar y añadir";
        }
        return FamilyReply(proposal, expires: expires,
            buttons: [Option(execution, verb, "y"), Option(execution, "Cancelar", "x")]);
    }

    private async Task<(HouseholdMember[] People, TelegramProducedAnswer? Feedback)> ResolveParticipantsAsync(AuthorizedTelegramShopping actor,
        CreateSelfAgendaEvent agenda, CancellationToken ct)
    {
        var members = await household.GetMembersAsync(actor.Pairing.FamilyId, ct) ?? [];
        var requester = members.SingleOrDefault(m => m.Id == actor.Binding.PersonId);
        if (requester is null) return ([], FamilyReply("No puedo verificar tu acceso a la Agenda."));
        if (agenda.Participants is null) return ([requester], null);
        var people = new List<HouseholdMember>();
        foreach (var name in agenda.Participants)
        {
            if (string.IsNullOrWhiteSpace(name)) continue;
            var matches = members.Where(m => string.Equals(m.DisplayName, name.Trim(), StringComparison.OrdinalIgnoreCase)
                || string.Equals(m.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matches.Length != 1)
                return ([], FamilyReply(matches.Length == 0 ? $"No encuentro a «{name}». ¿Quién participa?"
                    : $"Hay varias personas llamadas «{name}». ¿A quién te refieres?") with { ForceReply = true });
            if (!people.Contains(matches[0])) people.Add(matches[0]);
        }
        if (people.Count == 0) return ([requester], null);
        if (requester.Role != "Adult" && (people.Count != 1 || people[0].Id != requester.Id))
            return ([], FamilyReply("Solo puedes crear planes para ti. Una persona adulta puede hacerlo para los demás."));
        return (people.ToArray(), null);
    }

    private async Task<CalendarPlanRecord[]> OverlapsAsync(Guid familyId, HouseholdMember[] people,
        CreateSelfAgendaEvent agenda, CancellationToken ct)
    {
        var overlaps = new List<CalendarPlanRecord>();
        foreach (var person in people)
            overlaps.AddRange(await familyActions!.OverlapsAsync(familyId, person.Id, agenda, ct));
        return overlaps.DistinctBy(plan => plan.Id).ToArray();
    }

    private static string PlanQuestion(CreateSelfAgendaEvent plan, HouseholdMember[] people,
        CalendarPlanRecord[] overlaps, Guid requester)
    {
        var other = people.Any(person => person.Id != requester);
        var names = string.Join(", ", people.Select(person => SingleLine(person.DisplayName)));
        var target = other ? $"a la Agenda de {names}" : "a tu Agenda";
        var question = $"¿Añado «{SingleLine(plan.Title)}» {target} {When(plan.Date, plan.Time)}?";
        if (!other) return question + OverlapText(overlaps);
        foreach (var person in people)
        {
            var conflicts = overlaps.Where(item => item.ParticipantIds.Contains(person.Id)).ToArray();
            if (conflicts.Length > 0) question += $"\n{SingleLine(person.DisplayName)}:" + OverlapText(conflicts);
        }
        return question + "\nAvisaré al grupo, al terminar las horas de silencio si están activas.";
    }

    private async Task<TelegramProducedAnswer> CreateAgendaAsync(TelegramExecutionRecord execution, AuthorizedTelegramShopping current,
        TelegramShoppingProposal proposal, CreateSelfAgendaEvent agenda, Guid[]? participantIds, Guid[] shownOverlaps, CancellationToken ct)
    {
        var (people, error) = await ResolveParticipantsAsync(current, agenda, ct);
        var ids = people.Select(person => person.Id).ToArray();
        if (error is not null || !ids.SequenceEqual(participantIds ?? [current.Binding.PersonId]))
            return FamilyReply("No puedo confirmar los participantes. Vuelve a pedir el plan.");
        // The member decides about an overlap. One that appeared after the offer is told with the result.
        var unseen = (await OverlapsAsync(execution.FamilyId, people, agenda, ct)).Where(plan => !shownOverlaps.Contains(plan.Id)).ToArray();
        var response = await calendarWriter.SchedulePlanAsync(agenda.Title, execution.FamilyId,
            agenda.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), TelegramFamilyActionPlanning.FormatClock(agenda.Time),
            null, null, null, null, ids, null, current.Binding.UserId, ct);
        proposal.CreatedPlanId = response.CalendarEventId;
        var forOthers = ids.Any(id => id != current.Binding.PersonId);
        return AgendaCreated(response.CalendarEventId, agenda.Date, agenda.Time, response.Title, ids, forOthers, unseen);
    }

    private async Task<TelegramProducedAnswer?> RecoverAgendaAsync(TelegramShoppingProposal proposal, CancellationToken ct)
    {
        var plan = await calendarPlans.FindAsync(proposal.FamilyId, proposal.CreatedPlanId!.Value, ct);
        if (plan is not { IsCancelled: false, Time: { } time }) return null;
        return AgendaCreated(plan.Id, plan.Date, time, plan.Title, plan.ParticipantIds.ToArray(),
            plan.ParticipantIds.Any(id => id != proposal.PersonId));
    }

    public async Task<bool> IsAgendaEvidenceCurrentAsync(TelegramExecutionRecord execution, TelegramAgendaActionEvidence? evidence, CancellationToken ct)
    {
        if (evidence is null) return true;
        if (!execution.IsFamilyAction || execution.BindingId is not { } bindingId) return false;
        var actor = await db.Set<TelegramIdentityBindingRecord>().AsNoTracking().Where(binding => binding.Id == bindingId
            && binding.Revision == execution.BindingRevision && binding.RevokedAtUtc == null)
            .Select(binding => (Guid?)binding.PersonId).SingleOrDefaultAsync(ct);
        var found = await calendarPlans.FindAsync(execution.FamilyId, evidence.PlanId, ct);
        var plan = found is { IsCancelled: false } ? found : null;
        // A Moment Plan has a start time and no end date; a Range Plan has both.
        return actor is { } person && plan is not null && plan.ParticipantIds.ToHashSet().SetEquals(evidence.ParticipantIds ?? [person])
            && plan.Time is not null && plan.EndDate is null
            && plan.Title == evidence.Title && plan.Date == evidence.Date && plan.Time == evidence.Time;
    }

    private TelegramProducedAnswer AgendaCreated(Guid id, DateOnly date, TimeOnly time, string title,
        Guid[] ids, bool forOthers, IReadOnlyList<CalendarPlanRecord>? unseenOverlaps = null)
    {
        var link = links.InboxCaptureUrl is { } url ? new Uri(new Uri(url),
            FormattableString.Invariant($"agenda?date={date:yyyy-MM-dd}")).AbsoluteUri : null;
        var text = forOthers ? "Plan creado. Avisaré al grupo." :
            $"Añadí «{SingleLine(title)}» a tu Agenda {When(date, time)}." + OverlapText(unseenOverlaps ?? []);
        return FamilyReply(text, agendaEvidence: new(id, date, time, title, ids), buttons: OpenLink("Abrir Agenda", link));
    }

    private TelegramProducedAnswer ListCreated(TelegramExecutionRecord execution, Guid id, string? name) =>
        FamilyReply(name is null ? "He creado la lista de compra." : $"He creado la lista de compra «{SingleLine(name)}».",
            evidence: [new(id, name)], buttons: UndoAnd(execution, OpenLink("Abrir lista", ListUrl(id))));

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

    private static string OverlapText(IReadOnlyList<CalendarPlanRecord> plans)
    {
        const int shown = 3;
        if (plans.Count == 0) return string.Empty;
        var names = string.Join("; ", plans.Take(shown).Select(plan => $"«{SingleLine(plan.Title)}», {Interval(plan)}"));
        return $"\nCoincide con {names}{(plans.Count > shown ? $" y {plans.Count - shown} más" : "")}.";
    }

    private static string Interval(CalendarPlanRecord plan)
    {
        var (start, end) = (TelegramFamilyActionPlanning.FormatClock(plan.Time!.Value), TelegramFamilyActionPlanning.FormatClock(plan.EndTime!.Value));
        return plan.EndDate == plan.Date ? $"de {start} a {end}" : $"desde el {Day(plan.Date)} a las {start} hasta el {Day(plan.EndDate!.Value)} a las {end}";

        static string Day(DateOnly date) => date.ToString("d 'de' MMMM", CultureInfo.GetCultureInfo("es-ES"));
    }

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
