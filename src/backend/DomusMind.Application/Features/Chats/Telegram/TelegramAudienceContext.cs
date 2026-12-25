using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Temporal;
using DomusMind.Domain.Calendar;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Domain.Family;
using DomusMind.Modules.HouseholdAssets.Contracts;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

// Typed projection before materialization. External calendars, Chat history and Inbox have no entry here.
public sealed class TelegramAudienceContext(IDomusMindDbContext db, IAssetReader assets, IHouseholdListReader listsReader)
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
            var overview = await assets.ListActiveAsync(authorization.Pairing.FamilyId, scope.ResourceIds,
                all, question.PropertiesOnly, limit + 1, ct);
            rows.AddRange(overview.Select(asset => new TelegramReadRow(asset.Id, "Activo", asset.Name,
                null, null, null, null, null, null, null, null, null, asset.Category)));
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
            if (item.DueDate is { } due) rows.Add(new(item.ListId, "Elemento", item.Name, due, Parent: item.ListName));
            else if (item.Reminder is { } reminder)
            {
                var local = TimeZoneInfo.ConvertTime(reminder, scope.TimeZone);
                rows.Add(new(item.ListId, "Elemento", item.Name, DateOnly.FromDateTime(local.DateTime), TimeOnly.FromDateTime(local.DateTime), Parent: item.ListName));
            }
            else foreach (var date in RepeatExpansion.GetFireDates(item.Repeat, q.From, q.To).Distinct())
                rows.Add(new(item.ListId, "Elemento", item.Name, date, Parent: item.ListName));
        }
        // A bounded source scan can omit non-firing repeats; preserve a visible truncation signal.
        return items.Count > limit;
    }
}
