using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Temporal;
using DomusMind.Application.Features.Lists;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Domain.HouseholdAssets;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

// Typed projection before materialization. External calendars, Chat history and Inbox have no entry here.
public sealed class TelegramAudienceContext(IDomusMindDbContext db)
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
            var ids = scope.ResourceIds.Select(CalendarEventId.From).ToArray();
            rows.AddRange(await db.Set<CalendarEvent>().AsNoTracking().Where(x => x.FamilyId == family
                && x.Status == EventStatus.Scheduled && (all || ids.Contains(x.Id))
                && x.Time.Date <= question.To && (x.Time.EndDate ?? x.Time.Date) >= question.From)
                .OrderBy(x => x.Time.Date).ThenBy(x => x.Time.Time).ThenBy(x => x.Id).Take(limit + 1)
                .Select(x => new TelegramReadRow(x.Id.Value, "Plan", x.Title.Value, x.Time.Date, x.Time.Time,
                    x.Time.EndDate, x.Time.EndTime, null, null, null, null)).ToListAsync(ct));
        }
        if (capability is "Agenda" or "Tasks")
        {
            var ids = scope.ResourceIds.Select(TaskId.From).ToArray(); var includeUndated = capability == "Tasks" && !question.HasExplicitPeriod;
            rows.AddRange(await db.Set<HouseholdTask>().AsNoTracking().Where(x => x.FamilyId == family
                && x.Status == HouseholdTaskStatus.Pending && (all || ids.Contains(x.Id))
                && (includeUndated && x.Schedule.Date == null || x.Schedule.Date >= question.From && x.Schedule.Date <= question.To))
                .OrderBy(x => x.Schedule.Date).ThenBy(x => x.Schedule.Time).ThenBy(x => x.Id).Take(limit + 1)
                .Select(x => new TelegramReadRow(x.Id.Value, "Tarea", x.Title.Value, x.Schedule.Date, x.Schedule.Time,
                    null, null, null, null, x.AssigneeId.HasValue ? x.AssigneeId.Value.Value : null, null)).ToListAsync(ct));
        }
        if (capability is "Agenda" or "Lists") sourceTruncated = await AddLists(rows, family, scope, question, limit, ct);
        if (capability == "Areas")
        {
            var ids = scope.ResourceIds.Select(ResponsibilityDomainId.From).ToArray();
            rows.AddRange(await db.Set<ResponsibilityDomain>().AsNoTracking().Where(x => x.FamilyId == family
                && !x.IsArchived && (all || ids.Contains(x.Id))).OrderBy(x => x.Id).Take(limit + 1)
                .Select(x => new TelegramReadRow(x.Id.Value, "Área", x.Name.Value, null, null, null, null,
                    null, null, x.PrimaryOwnerId.HasValue ? x.PrimaryOwnerId.Value.Value : null, null)).ToListAsync(ct));
        }
        if (capability == "Assets")
        {
            var ids = scope.ResourceIds.Select(AssetId.From).ToArray();
            rows.AddRange(await db.Set<Asset>().AsNoTracking()
                .Where(asset => asset.FamilyId == family && !asset.IsArchived && (all || ids.Contains(asset.Id))
                    && (!question.PropertiesOnly || asset.Category == "Property"))
                .OrderBy(asset => asset.Name).ThenBy(asset => asset.Id).Take(limit + 1)
                .Select(asset => new TelegramReadRow(asset.Id.Value, "Activo", asset.Name,
                    null, null, null, null, null, null, null, null, null, asset.Category)).ToListAsync(ct));
        }
        if (householdDay)
            sourceTruncated |= await SharedHouseholdAgendaProjection.AddDayAsync(db, family, question.From, rows, limit, ct);
        var ordered = question.PendingShopping || question.ListCatalog
            ? rows.ToArray()
            : rows.OrderBy(x => x.Date).ThenBy(x => x.Time).ThenBy(x => x.ResourceId).ToArray();
        var truncated = sourceTruncated || ordered.Length > limit; var selected = ordered.Take(limit).ToArray();
        var people = selected.Where(x => x.PersonId is not null).Select(x => MemberId.From(x.PersonId!.Value)).Distinct().ToArray();
        var names = await db.Set<Domain.Family.Family>().AsNoTracking().Where(x => x.Id == family).SelectMany(x => x.Members)
            .Where(x => people.Contains(x.Id)).Select(x => new { x.Id, Name = x.Name.Value }).ToDictionaryAsync(x => x.Id.Value, x => x.Name, ct);
        selected = selected.Select(x => x.PersonId is { } id && names.TryGetValue(id, out var name) ? x with { PersonName = name } : x).ToArray();
        return new(capability, question.From, question.To, scope.TimeZone.Id, selected, truncated,
            householdDay ? "Agenda compartida del hogar. Los calendarios personales quedan fuera de este alcance."
                : capability == "Agenda" ? "Planes, tareas con fecha y elementos fechados de listas compartidas del alcance autorizado. No incluye calendarios externos ni notas." : question.PendingShopping
                ? "Productos pendientes de las listas de compra compartidas autorizadas."
                : "Sólo recursos compartidos del alcance autorizado.");
    }

    private async Task<bool> AddLists(List<TelegramReadRow> rows, FamilyId family, TelegramReadScope scope, TelegramQuestion q, int limit, CancellationToken ct)
    {
        var ids = scope.ResourceIds.Select(ListId.From).ToArray(); var all = scope.AllSharedResources;
        var lists = db.Set<SharedList>().ForHouseholdGroup(family)
            .Where(x => !x.IsArchived && (all || ids.Contains(x.Id)));
        if (q.Capability == "Lists")
        {
            if (q.PendingShopping) lists = lists.OfShoppingKind();
            var orderedLists = q.ListCatalog ? lists.OrderBy(x => x.Name).ThenBy(x => x.Id) : lists.OrderBy(x => x.Id);
            var headers = await orderedLists.Take(limit + 1)
                .Select(x => new { x.Id, Name = x.Name.Value }).ToListAsync(ct);
            rows.AddRange(headers.Select(x => new TelegramReadRow(x.Id.Value, "Lista", x.Name)));
            if (q.ListCatalog) return headers.Count > limit;
            var selected = headers.Take(limit).Select(x => x.Id).ToArray();
            rows.AddRange(await lists.Where(x => selected.Contains(x.Id)).SelectMany(l => l.Items, (l, i) => new { l, i })
                .Where(x => !q.PendingShopping || !x.i.Checked)
                .OrderBy(x => x.l.Id).ThenBy(x => x.i.Order).Take(limit + 1)
                .Select(x => new TelegramReadRow(x.l.Id.Value, "Elemento", x.i.Name.Value, null, null, null, null,
                    x.l.Name.Value, x.i.Checked, null, null, x.i.Quantity)).ToListAsync(ct));
            return headers.Count > limit;
        }
        var startLocal = q.From.ToDateTime(TimeOnly.MinValue); var endLocal = q.To.AddDays(1).ToDateTime(TimeOnly.MinValue);
        if (scope.TimeZone.IsInvalidTime(startLocal) || scope.TimeZone.IsInvalidTime(endLocal))
            throw new TelegramOperationException("date_zone_ambiguous");
        var fromUtc = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(startLocal, scope.TimeZone));
        var untilUtc = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(endLocal, scope.TimeZone));
        var items = await lists.SelectMany(l => l.Items, (l, i) => new { List = l, Item = i })
            .Where(x => !x.Item.Checked && (x.Item.DueDate >= q.From && x.Item.DueDate <= q.To
                || x.Item.DueDate == null && x.Item.Reminder >= fromUtc && x.Item.Reminder < untilUtc
                || x.Item.DueDate == null && x.Item.Reminder == null && x.Item.Repeat != null))
            .OrderBy(x => x.List.Id).ThenBy(x => x.Item.Order).Take(limit + 1)
            .Select(x => new { ListId = x.List.Id, ListName = x.List.Name.Value, Name = x.Item.Name.Value,
                x.Item.DueDate, x.Item.Reminder, x.Item.Repeat }).ToListAsync(ct);
        foreach (var item in items)
        {
            if (item.DueDate is { } due) rows.Add(new(item.ListId.Value, "Elemento", item.Name, due, Parent: item.ListName));
            else if (item.Reminder is { } reminder)
            {
                var local = TimeZoneInfo.ConvertTime(reminder, scope.TimeZone);
                rows.Add(new(item.ListId.Value, "Elemento", item.Name, DateOnly.FromDateTime(local.DateTime), TimeOnly.FromDateTime(local.DateTime), Parent: item.ListName));
            }
            else foreach (var date in RepeatExpansion.GetFireDates(item.Repeat, q.From, q.To).Distinct())
                rows.Add(new(item.ListId.Value, "Elemento", item.Name, date, Parent: item.ListName));
        }
        // A bounded source scan can omit non-firing repeats; preserve a visible truncation signal.
        return items.Count > limit;
    }
}
