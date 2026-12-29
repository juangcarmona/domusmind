using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Temporal;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Domain.Family;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.HouseholdAssets.Contracts;
using DomusMind.Modules.MealPlanning.Contracts;
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Modules.Tasks.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

// Typed projection before materialization. External calendars, Chat history and Inbox have no entry here.
public sealed class TelegramAudienceContext(IHouseholdReader household, IResponsibilityAreaReader areas, IAssetReader assets, IHouseholdListReader listsReader, ITaskReader taskReader,
    ICalendarPlanReader plans, IMealPlanAgendaReader meals)
{
    private const int ScopedReadLimit = 20;
    private const int HouseholdDirectLimit = 64;
    public async Task<TelegramReadProjection> ReadAsync(AuthorizedTelegramRead authorization, TelegramQuestion question, CancellationToken ct)
    {
        var scope = authorization.Scope; var capability = question.Capability;
        if (capability is null || !scope.Allows(capability) || question.To < question.From
            || question.To.DayNumber - question.From.DayNumber > 30) throw new TelegramOperationException("read_scope_denied");
        var directHouseholdRead = !question.NeedsInference && scope.AllSharedResources
            && authorization.Grant.ExpiresAtUtc is null
            && TelegramSharedAgenda.IsHouseholdReadScope(TelegramReadScope.Parse(authorization.Grant)?.Capabilities ?? []);
        var householdDay = directHouseholdRead && capability == "Agenda" && question.From == question.To;
        // Full household reads can use more of the existing four-part delivery budget.
        // Narrow grants and any model context keep the smaller bound.
        var limit = householdDay || directHouseholdRead && capability is ("Lists" or "Assets")
            ? HouseholdDirectLimit : ScopedReadLimit;
        var family = FamilyId.From(authorization.Pairing.FamilyId); var rows = new List<TelegramReadRow>();
        var all = scope.AllSharedResources; var sourceTruncated = false;
        if (capability == "Agenda")
        {
            var scheduled = await plans.GetScheduledAsync(family.Value, all ? null : scope.ResourceIds,
                question.From, question.To, limit + 1, ct);
            rows.AddRange(scheduled.Select(x => new TelegramReadRow(x.Id, "Plan", x.Title, x.Date, x.Time,
                x.EndDate, x.EndTime, null, null, null, null)));
        }
        if (capability is "Agenda" or "Tasks")
        {
            var includeUndated = capability == "Tasks" && !question.HasExplicitPeriod;
            var tasks = await taskReader.ListAsync(authorization.Pairing.FamilyId, new TaskListFilter(
                PendingOnly: true, DueFrom: question.From, DueTo: question.To, IncludeUndated: includeUndated,
                Ids: all ? null : scope.ResourceIds.ToArray(), Order: TaskOrder.ByDueDate, Limit: limit + 1), ct);
            rows.AddRange(tasks.Select(x => new TelegramReadRow(x.Id, "Tarea", x.Title, x.DueDate, x.DueTime,
                null, null, null, null, x.AssigneeId, null)));
        }
        if (capability is "Agenda" or "Lists") sourceTruncated = await AddLists(rows, family, scope, question, limit, ct);
        if (capability == "Areas")
        {
            var selectedAreas = await areas.GetActiveAsync(authorization.Pairing.FamilyId,
                all ? null : scope.ResourceIds, limit + 1, ct);
            rows.AddRange(selectedAreas.Select(x => new TelegramReadRow(x.Id, "Área", x.Name,
                null, null, null, null, null, null, x.PrimaryOwnerId, null)));
        }
        if (capability == "Assets")
        {
            var overview = await assets.ListActiveAsync(authorization.Pairing.FamilyId, scope.ResourceIds,
                all, question.PropertiesOnly, limit + 1, ct);
            rows.AddRange(overview.Select(asset => new TelegramReadRow(asset.Id, "Activo", asset.Name,
                null, null, null, null, null, null, null, null, null, asset.Category)));
        }
        if (householdDay)
            sourceTruncated |= await SharedHouseholdAgendaProjection.AddDayAsync(household, plans, taskReader, meals, family, question.From, rows, limit, ct);
        var ordered = question.PendingShopping || question.ListCatalog
            ? rows.ToArray()
            : rows.OrderBy(x => x.Date).ThenBy(x => x.Time).ThenBy(x => x.ResourceId).ToArray();
        var truncated = sourceTruncated || ordered.Length > limit; var selected = ordered.Take(limit).ToArray();
        var people = selected.Where(x => x.PersonId is not null).Select(x => MemberId.From(x.PersonId!.Value)).Distinct().ToArray();
        var names = (await household.GetMembersAsync(family.Value, ct) ?? [])
            .Where(x => people.Contains(MemberId.From(x.Id))).ToDictionary(x => x.Id, x => x.Name);
        selected = selected.Select(x => x.PersonId is { } id && names.TryGetValue(id, out var name) ? x with { PersonName = name } : x).ToArray();
        return new(capability, question.From, question.To, scope.TimeZone.Id, selected, truncated,
            householdDay ? "Agenda compartida del hogar. Los calendarios personales quedan fuera de este alcance."
                : capability == "Agenda" ? "Planes, tareas con fecha y elementos fechados de listas compartidas del alcance autorizado. No incluye calendarios externos ni notas." : question.PendingShopping
                ? "Productos pendientes de las listas de compra compartidas autorizadas."
                : "Sólo recursos compartidos del alcance autorizado.");
    }

    private async Task<bool> AddLists(List<TelegramReadRow> rows, FamilyId family, TelegramReadScope scope, TelegramQuestion q, int limit, CancellationToken ct)
    {
        IReadOnlyCollection<Guid>? allowed = scope.AllSharedResources ? null : scope.ResourceIds;
        if (q.Capability == "Lists")
        {
            var headers = await listsReader.ReadHeadersAsync(family.Value, allowed, q.PendingShopping, q.ListCatalog,
                limit + 1, ct);
            rows.AddRange(headers.Select(x => new TelegramReadRow(x.Id, "Lista", x.Name)));
            if (q.ListCatalog) return headers.Count > limit;
            var selected = headers.Take(limit).Select(x => x.Id).ToArray();
            rows.AddRange((await listsReader.ReadItemsAsync(family.Value, allowed, selected, q.PendingShopping,
                q.PendingShopping, limit + 1, ct))
                .Select(x => new TelegramReadRow(x.ListId, "Elemento", x.Name, null, null, null, null,
                    x.ListName, x.Checked, null, null, x.Quantity)));
            return headers.Count > limit;
        }
        var startLocal = q.From.ToDateTime(TimeOnly.MinValue); var endLocal = q.To.AddDays(1).ToDateTime(TimeOnly.MinValue);
        if (scope.TimeZone.IsInvalidTime(startLocal) || scope.TimeZone.IsInvalidTime(endLocal))
            throw new TelegramOperationException("date_zone_ambiguous");
        var fromUtc = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(startLocal, scope.TimeZone));
        var untilUtc = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(endLocal, scope.TimeZone));
        var items = await listsReader.ReadDatedItemsAsync(family.Value, allowed, q.From, q.To, fromUtc, untilUtc,
            limit + 1, ct);
        foreach (var item in items)
        {
            var days = RepeatExpansion.GetFireDates(item.Repeat, item.RepeatStartsOn, q.From, q.To).ToHashSet();
            if (item.DueDate is { } due && due >= q.From && due <= q.To) days.Add(due);
            if (item.Reminder is { } reminder && reminder >= fromUtc && reminder < untilUtc)
            {
                var local = TimeZoneInfo.ConvertTime(reminder, scope.TimeZone);
                var date = DateOnly.FromDateTime(local.DateTime);
                days.Remove(date);
                rows.Add(new(item.ListId, "Elemento", item.Name, date, TimeOnly.FromDateTime(local.DateTime), Parent: item.ListName));
            }
            foreach (var date in days.Order())
                rows.Add(new(item.ListId, "Elemento", item.Name, date, Parent: item.ListName));
        }
        // A bounded source scan can omit non-firing repeats; preserve a visible truncation signal.
        return items.Count > limit;
    }
}
