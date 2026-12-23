using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Temporal;
using DomusMind.Application.Features.Lists;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Domain.HouseholdAssets;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

// Typed projection before materialization. Chat history and Inbox have no entry here. Personal calendars enter only
// through TelegramPersonalCalendars, when the caller asks for them and never for a model context.
public sealed class TelegramAudienceContext(IDomusMindDbContext db, TimeProvider clock)
{
    private const int ScopedReadLimit = 20;
    private const int HouseholdDirectLimit = 64;
    private const int SourceLimit = 512;
    public async Task<TelegramReadProjection> ReadAsync(AuthorizedTelegramRead authorization, TelegramQuestion question, CancellationToken ct)
    {
        var scope = authorization.Scope; var capability = question.Capability;
        if (capability is null || !scope.Allows(capability) || question.To < question.From
            || question.To.DayNumber - question.From.DayNumber > 30) throw new TelegramOperationException("read_scope_denied");
        var directHouseholdRead = !question.NeedsInference && scope.AllSharedResources
            && authorization.Grant.ExpiresAtUtc is null
            && TelegramSharedAgenda.IsHouseholdReadScope(TelegramReadScope.Parse(authorization.Grant)?.Capabilities ?? []);
        var householdAgenda = directHouseholdRead && capability == "Agenda";
        // Full household reads can use more of the existing four-part delivery budget.
        // Narrow grants and any model context keep the smaller bound.
        // Several days of routines need room, up to what four messages can carry.
        var limit = householdAgenda ? HouseholdDirectLimit * Math.Min(question.To.DayNumber - question.From.DayNumber + 1, 4)
            : directHouseholdRead && capability is ("Lists" or "Assets") ? HouseholdDirectLimit : ScopedReadLimit;
        var family = FamilyId.From(authorization.Pairing.FamilyId); var rows = new List<TelegramReadRow>();
        var all = scope.AllSharedResources; var sourceTruncated = false;
        IReadOnlyList<Guid> asked = []; IReadOnlyList<TelegramAgendaMember> members = []; IReadOnlyList<Guid> unread = [];
        var hasCalendars = false; var ownDay = false;
        if (capability == "Agenda")
        {
            members = await MembersAsync(family, ct);
            if (question.Subject is { } subject)
            {
                (asked, var problem) = subject.Resolve(members, authorization.RequesterId);
                if (problem is not null)
                    return new(capability, question.From, question.To, scope.TimeZone.Id, [], false, "") { Clarification = problem };
                ownDay = asked.Count == 1 && asked[0] == authorization.RequesterId;
            }
            var ids = scope.ResourceIds.Select(CalendarEventId.From).ToArray();
            // Participants are stored as JSON, so the filter by person runs after the bounded read.
            var plans = await db.Set<CalendarEvent>().AsNoTracking().Where(x => x.FamilyId == family
                && x.Status == EventStatus.Scheduled && (all || ids.Contains(x.Id))
                && x.Time.Date <= question.To && (x.Time.EndDate ?? x.Time.Date) >= question.From)
                .OrderBy(x => x.Time.Date).ThenBy(x => x.Time.Time).ThenBy(x => x.Id).Take(SourceLimit + 1).ToListAsync(ct);
            sourceTruncated = plans.Count > SourceLimit;
            rows.AddRange(plans.Where(x => asked.Count == 0 || x.ParticipantIds.Count == 0 || x.ParticipantIds.Any(id => asked.Contains(id.Value)))
                .Select(x => new TelegramReadRow(x.Id.Value, "Plan", x.Title.Value, x.Time.Date, x.Time.Time,
                    x.Time.EndDate, x.Time.EndTime, People: x.ParticipantIds.Select(id => id.Value).ToArray())));
        }
        if (capability is "Agenda" or "Tasks")
        {
            var ids = scope.ResourceIds.Select(TaskId.From).ToArray(); var includeUndated = capability == "Tasks" && !question.HasExplicitPeriod;
            var bound = asked.Count > 0 ? SourceLimit : limit;
            var tasks = await db.Set<HouseholdTask>().AsNoTracking().Where(x => x.FamilyId == family
                && x.Status == HouseholdTaskStatus.Pending && (all || ids.Contains(x.Id))
                && (includeUndated && x.Schedule.Date == null || x.Schedule.Date >= question.From && x.Schedule.Date <= question.To))
                .OrderBy(x => x.Schedule.Date).ThenBy(x => x.Schedule.Time).ThenBy(x => x.Id).Take(bound + 1)
                .Select(x => new TelegramReadRow(x.Id.Value, "Tarea", x.Title.Value, x.Schedule.Date, x.Schedule.Time,
                    null, null, null, null, x.AssigneeId.HasValue ? x.AssigneeId.Value.Value : null, null)).ToListAsync(ct);
            sourceTruncated |= tasks.Count > bound;
            rows.AddRange(tasks.Where(x => asked.Count == 0 || x.PersonId is { } person && asked.Contains(person))
                .Select(x => x.PersonId is { } person ? x with { People = [person] } : x));
        }
        if (capability is "Agenda" or "Lists") sourceTruncated |= await AddLists(rows, family, scope, question, asked, limit, ct);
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
        if (householdAgenda)
            for (var day = question.From; day <= question.To; day = day.AddDays(1))
                sourceTruncated |= await SharedHouseholdAgendaProjection.AddDayAsync(db, family, day, asked, rows, limit, ct);
        if (householdAgenda && question.IncludesPersonalCalendars)
        {
            var calendars = await TelegramPersonalCalendars.ReadAsync(db, family, asked.Count > 0 ? asked : members.Select(x => x.Id).ToArray(),
                ownDay ? authorization.RequesterId : null, question.From, question.To, scope.TimeZone, clock.GetUtcNow().UtcDateTime, SourceLimit, ct);
            rows.AddRange(calendars.Rows); unread = calendars.UnreadPeople; hasCalendars = calendars.HasCalendars; sourceTruncated |= calendars.Truncated;
        }
        var ordered = question.PendingShopping || question.ListCatalog
            ? rows.ToArray()
            : rows.OrderBy(x => x.Date).ThenBy(x => x.Time).ThenBy(x => x.ResourceId).ToArray();
        var truncated = sourceTruncated || ordered.Length > limit; var selected = ordered.Take(limit).ToArray();
        var people = selected.Where(x => x.PersonId is not null).Select(x => MemberId.From(x.PersonId!.Value)).Distinct().ToArray();
        var names = await db.Set<Domain.Family.Family>().AsNoTracking().Where(x => x.Id == family).SelectMany(x => x.Members)
            .Where(x => people.Contains(x.Id)).Select(x => new { x.Id, Name = x.PreferredName ?? x.Name.Value }).ToDictionaryAsync(x => x.Id.Value, x => x.Name, ct);
        if (capability == "Agenda") foreach (var member in members) names[member.Id] = member.DisplayName;
        selected = selected.Select(x => x.PersonId is { } id && names.TryGetValue(id, out var name) ? x with { PersonName = name }
            : x.People is { Count: > 0 } several ? x with { PersonName = string.Join(", ", several.Where(names.ContainsKey).Select(person => names[person]).Order(StringComparer.Ordinal)) is { Length: > 0 } joined ? joined : null }
            : x).ToArray();
        return new(capability, question.From, question.To, scope.TimeZone.Id, selected, truncated,
            householdAgenda ? AgendaCoverage(question, asked, hasCalendars, ownDay)
                : capability == "Agenda" ? "Planes, tareas con fecha y elementos fechados de listas compartidas del alcance autorizado. No incluye calendarios externos ni notas." : question.PendingShopping
                ? "Productos pendientes de las listas de compra compartidas autorizadas."
                : "Sólo recursos compartidos del alcance autorizado.")
            { People = members, AskedPeople = asked, UnreadCalendars = unread };
    }

    private static string AgendaCoverage(TelegramQuestion question, IReadOnlyList<Guid> asked, bool hasCalendars, bool ownDay) =>
        !question.IncludesPersonalCalendars ? "Agenda compartida del hogar. Los calendarios personales quedan fuera de este resumen."
            : !hasCalendars ? asked.Count == 0 ? "Agenda compartida del hogar." : "No hay calendarios personales conectados."
            : ownDay ? "Incluye tus calendarios personales. Todo el grupo puede leer esta respuesta."
            : "De los calendarios personales solo se ve cuándo hay alguien ocupado.";

    private async Task<IReadOnlyList<TelegramAgendaMember>> MembersAsync(FamilyId family, CancellationToken ct) =>
        await db.Set<Domain.Family.Family>().AsNoTracking().Where(x => x.Id == family).SelectMany(x => x.Members)
            .OrderBy(x => x.BirthDate == null).ThenBy(x => x.BirthDate).ThenBy(x => x.JoinedAtUtc)
            .Select(x => new TelegramAgendaMember(x.Id.Value, x.Name.Value, x.PreferredName, x.Role == MemberRole.Pet)).ToListAsync(ct);

    private async Task<bool> AddLists(List<TelegramReadRow> rows, FamilyId family, TelegramReadScope scope, TelegramQuestion q, IReadOnlyList<Guid> asked, int limit, CancellationToken ct)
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
                || x.Item.Reminder >= fromUtc && x.Item.Reminder < untilUtc || x.Item.Repeat != null))
            .OrderBy(x => x.List.Id).ThenBy(x => x.Item.Order).Take(limit + 1)
            .Select(x => new { ListId = x.List.Id, ListName = x.List.Name.Value, Name = x.Item.Name.Value,
                x.Item.DueDate, x.Item.Reminder, x.Item.Repeat, x.Item.TargetMemberId }).ToListAsync(ct);
        foreach (var item in items)
        {
            if (asked.Count > 0 && item.TargetMemberId is { } target && !asked.Contains(target)) continue;
            // A due date, a reminder and a repeat each place the item on a day (BR-LISTS-AGENDA-PROJECTION). A day shows it once.
            var days = new Dictionary<DateOnly, TimeOnly?>();
            if (item.Reminder is { } reminder && reminder >= fromUtc && reminder < untilUtc)
            {
                var local = TimeZoneInfo.ConvertTime(reminder, scope.TimeZone);
                days[DateOnly.FromDateTime(local.DateTime)] = TimeOnly.FromDateTime(local.DateTime);
            }
            if (item.DueDate is { } due && due >= q.From && due <= q.To) days.TryAdd(due, null);
            foreach (var date in RepeatExpansion.GetFireDates(item.Repeat, q.From, q.To)) days.TryAdd(date, null);
            foreach (var (date, time) in days)
                rows.Add(new(item.ListId.Value, "Elemento", item.Name, date, time, Parent: item.ListName,
                    People: item.TargetMemberId is { } person ? [person] : null));
        }
        // A bounded source scan can omit non-firing repeats; preserve a visible truncation signal.
        return items.Count > limit;
    }
}
