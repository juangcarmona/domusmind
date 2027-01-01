using System.Globalization;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Family.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using static DomusMind.Application.Features.Chats.Telegram.TelegramFamilyIntent;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed record ChangePlan(string Title, DateOnly? OriginalDate, TimeOnly? OriginalTime,
    DateOnly? Date, TimeOnly? Time, bool SameTime) : TelegramFamilyIntent("agenda.change");

internal sealed partial class TelegramShoppingActions
{
    private static string? PlanReply(string text) => text.Trim().ToLowerInvariant() switch
    {
        "sí" or "si" or "yes" => "accept",
        "no" => "cancel",
        _ => null,
    };

    private async Task<TelegramProducedAnswer?> ChoosePlanAsync(TelegramExecutionRecord execution,
        AuthorizedTelegramShopping proof, TelegramShoppingProposal snapshot, ProposalBody body, string choice, CancellationToken ct)
    {
        if (body.Options is not { } options || choice.Length != 1 || choice[0] < '1' || choice[0] - '1' >= options.Length)
            return null;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var current = await LockAndCheckAsync(execution, proof, ct);
        if (current is null) return null;
        var pending = await db.Set<TelegramShoppingProposal>().SingleAsync(x => x.Id == snapshot.Id, ct);
        if (!pending.BelongsTo(execution, current.Binding) || pending.DecisionExecutionId is not null
            || pending.ExpiresAtUtc <= clock.GetUtcNow().UtcDateTime) return null;
        var plan = await calendarPlans.FindAsync(execution.FamilyId, options[choice[0] - '1'], ct);
        if (plan is null || plan.IsCancelled)
        {
            await ConsumeOfferAsync(tx, execution, pending, ct);
            return FamilyReply("Ese plan ya no está activo.");
        }
        return await OfferPlanChangeAsync(tx, execution, current, body with { Options = null }, ct, pending, plan);
    }

    private async Task<TelegramProducedAnswer> OfferPlanChangeAsync(IDbContextTransaction tx, TelegramExecutionRecord execution,
        AuthorizedTelegramShopping current, ProposalBody body, CancellationToken ct,
        TelegramShoppingProposal? previous = null, CalendarPlanRecord? selected = null, bool changed = false)
    {
        var change = body.Change!;
        var settings = await household.GetSettingsAsync(execution.FamilyId, ct);
        if (settings?.TimeZoneId is null)
            return FamilyReply("Una persona gestora debe confirmar la zona horaria del hogar.");
        var members = await household.GetMembersAsync(execution.FamilyId, ct) ?? [];
        var actor = members.SingleOrDefault(x => x.Id == current.Binding.PersonId);
        if (actor is null) return FamilyReply("No puedo verificar tu acceso a la Agenda.");
        if (selected is null)
        {
            var plans = await calendarPlans.GetPlansAsync(execution.FamilyId, ct);
            var matches = plans.Where(plan => !plan.IsCancelled
                && plan.Title.Contains(change.Title.Trim(), StringComparison.OrdinalIgnoreCase)
                && (change.OriginalDate is null || plan.Date == change.OriginalDate)
                && (change.OriginalTime is null || plan.Time == change.OriginalTime)).ToArray();
            if (matches.Length == 0) return FamilyReply("No encuentro ese plan activo. ¿Cuál es su título en la Agenda?");
            if (matches.Length > ShoppingChoiceLimit) return FamilyReply("¿Cuál de esos planes? Indica el día y la hora.");
            if (matches.Length > 1)
            {
                var (_, expiry) = await RecordOfferAsync(tx, execution, current, Guid.Empty,
                    body with { Options = matches.Select(x => x.Id).ToArray() }, ct);
                var lines = matches.Select((plan, index) => $"{index + 1}. {DescribePlan(plan, members)}");
                return FamilyReply("¿Cuál de estos planes?\n" + string.Join("\n", lines), expires: expiry,
                    buttons: [.. matches.Select((plan, index) => Option(execution, $"{index + 1}. {Start(plan.Date, plan.Time)}", $"{index + 1}")),
                        Option(execution, "Cancelar", "x")]);
            }
            selected = matches[0];
        }

        if (!selected.MayChange(actor.Id, actor.Role))
            return FamilyReply("Solo puedes cambiar los planes que creaste para ti. Una persona adulta puede hacerlo.");
        var people = members.Where(x => selected.ParticipantIds.Contains(x.Id)).ToArray();
        if (people.Length != selected.ParticipantIds.Count) return FamilyReply("No puedo verificar los participantes del plan.");
        var description = DescribePlan(selected, members);
        var question = $"¿Seguro que quieres cancelar {description}?";
        if (change.Date is { } date)
        {
            var time = change.SameTime ? selected.Time : change.Time;
            if (selected.Time.HasValue != time.HasValue)
                return FamilyReply("El plan tiene otro tipo de horario. Indica el cambio completo en la Agenda.");
            if (selected.EndDate is { } end && date.DayNumber + (end.DayNumber - selected.Date.DayNumber) > DateOnly.MaxValue.DayNumber)
                return FamilyReply("La fecha de fin queda fuera del calendario. Elige otro día.");
            if (selected.EndDate is not null && time != selected.Time)
                return FamilyReply("¿A qué hora termina? Para cambiar el inicio y el fin, abre la Agenda.",
                    buttons: OpenLink("Abrir Agenda", AgendaLink(selected.Date)));
            question = $"¿Muevo {description} al {Start(date, time)}{End(selected, date)}?";
            if (time is { } start)
            {
                var agenda = new CreateSelfAgendaEvent(selected.Title, date, start);
                var affected = people.Length == 0 ? members : people;
                var overlaps = await OverlapsAsync(execution.FamilyId, affected.ToArray(), agenda, ct);
                foreach (var person in affected)
                {
                    var conflicts = overlaps.Where(x => x.Id != selected.Id && x.ParticipantIds.Contains(person.Id)).ToArray();
                    if (conflicts.Length > 0) question += $"\n{SingleLine(person.DisplayName)}:" + OverlapText(conflicts);
                }
            }
        }
        if (changed) question = "El plan cambió. No he hecho ningún cambio.\n" + question;
        if (execution.IsFamilyPolicyRequest) question += FamilyPolicyText;
        var (_, expires) = await RecordOfferAsync(tx, execution, current, Guid.Empty,
            body with { Target = selected, ApprovesPolicy = execution.IsFamilyPolicyRequest,
                DisclosureRevision = execution.IsFamilyPolicyRequest ? TelegramShoppingAuthority.CurrentFamilyActionDisclosure : null },
            ct, previous);
        return FamilyReply(question, expires: expires,
            buttons: [Option(execution, execution.IsFamilyPolicyRequest ? "Sí, activar y confirmar" : "Sí", "y"), Option(execution, "No", "x")]);
    }

    private static string Start(DateOnly date, TimeOnly? time) =>
        date.ToString("d 'de' MMMM 'de' yyyy", CultureInfo.GetCultureInfo("es-ES")) +
        (time is { } hour ? " a las " + TelegramFamilyActionPlanning.FormatClock(hour) : "");

    private static string DescribePlan(CalendarPlanRecord plan, IReadOnlyList<HouseholdMember> members)
    {
        var names = members.Where(x => plan.ParticipantIds.Contains(x.Id)).Select(x => SingleLine(x.DisplayName));
        var participants = plan.ParticipantIds.Count == 0 ? "todo el hogar" : string.Join(", ", names);
        var end = End(plan, plan.Date);
        return $"«{SingleLine(plan.Title)}» del {Start(plan.Date, plan.Time)}{end} ({participants})";
    }

    private static string End(CalendarPlanRecord plan, DateOnly start) =>
        plan.EndDate is { } end ? " hasta el " + Start(start.AddDays(end.DayNumber - plan.Date.DayNumber), plan.EndTime) : "";

    private async Task<TelegramProducedAnswer> ApplyPlanChangeAsync(AuthorizedTelegramShopping actor,
        CalendarPlanRecord plan, ChangePlan change, CancellationToken ct)
    {
        var date = change.Date ?? plan.Date;
        var time = change.SameTime ? plan.Time : change.Time;
        var members = await household.GetMembersAsync(plan.FamilyId, ct) ?? [];
        var description = DescribePlan(plan, members);
        var text = $"Cancelé {description}.";
        if (change.Date is null)
            await calendarWriter.CancelPlanAsync(plan.Id, actor.Binding.UserId, ct);
        else
        {
            var endDate = plan.EndDate?.AddDays(date.DayNumber - plan.Date.DayNumber);
            await calendarWriter.ReschedulePlanAsync(plan.Id, date, time, endDate, plan.EndTime, actor.Binding.UserId, ct);
            text = $"Moví {description} al {Start(date, time)}{End(plan, date)}.";
        }
        return FamilyReply(text, buttons: OpenLink("Abrir Agenda", AgendaLink(date)));
    }
}
