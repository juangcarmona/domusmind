using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.MealPlanning.GetMealPlansForAgenda;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using Microsoft.EntityFrameworkCore;
using MealType = DomusMind.Domain.MealPlanning.Enums.MealType;

namespace DomusMind.Application.Features.Chats.Telegram;

// The household Agenda includes routines for current members and the household meal plan.
// Personal calendar feeds stay outside this projection.
internal static class SharedHouseholdAgendaProjection
{
    internal static async Task<bool> AddDayAsync(IDomusMindDbContext db, FamilyId family, DateOnly day,
        IReadOnlyList<Guid> people, ICollection<TelegramReadRow> rows, int limit, CancellationToken ct)
    {
        var routinesTruncated = await AddRoutinesAsync(db, family, day, people, rows, limit, ct);
        // Notes and meals belong to the household, not to one person's day.
        if (people.Count > 0) return routinesTruncated;

        var notes = await db.Set<TimelineNote>().AsNoTracking().Where(note => note.FamilyId == family && note.Date == day)
            .OrderBy(note => note.CreatedAtUtc).ThenBy(note => note.Id).Take(limit + 1)
            .Select(note => new TelegramReadRow(note.Id.Value, "Nota de Agenda", note.Text, day,
                null, null, null, null, null, null, null, null, null)).ToListAsync(ct);
        foreach (var note in notes) rows.Add(note);

        var firstDaySetting = await db.Set<Domain.Family.Family>().AsNoTracking().Where(item => item.Id == family)
            .Select(item => item.FirstDayOfWeek).SingleAsync(ct);
        var firstDay = Enum.TryParse<DayOfWeek>(firstDaySetting, ignoreCase: true, out var configured) && Enum.IsDefined(configured)
            ? configured : DayOfWeek.Monday;
        var daysSinceStart = (7 + (int)day.DayOfWeek - (int)firstDay) % 7;
        var weekStart = day.AddDays(-Math.Min(daysSinceStart, day.DayNumber));
        var meals = await MealPlansForAgendaProjection.ReadAsync(db, family, weekStart, ct);
        foreach (var slot in meals.Slots.Where(item => item.DayOfWeek == day.DayOfWeek.ToString()))
        {
            var mealType = slot.MealType switch
            {
                nameof(MealType.Breakfast) => "Desayuno",
                nameof(MealType.MidMorningSnack) => "Media mañana",
                nameof(MealType.Lunch) => "Almuerzo",
                nameof(MealType.AfternoonSnack) => "Merienda",
                nameof(MealType.Dinner) => "Cena",
                _ => "Comida",
            };
            var title = slot.MealSourceType switch
            {
                "Leftovers" => "Sobras",
                "External" => "Fuera de casa",
                _ => slot.Label ?? slot.Notes,
            };
            if (!string.IsNullOrWhiteSpace(title))
                rows.Add(new(family.Value, "Plan de comidas", $"{mealType} · {title}", day));
        }
        return routinesTruncated || notes.Count > limit;
    }

    private static async Task<bool> AddRoutinesAsync(IDomusMindDbContext db, FamilyId family, DateOnly day,
        IReadOnlyList<Guid> people, ICollection<TelegramReadRow> rows, int limit, CancellationToken ct)
    {
        var routines = await db.Set<Routine>().AsNoTracking().Include("_targetMembers")
            .Where(item => item.FamilyId == family && item.Status == RoutineStatus.Active)
            .OrderBy(item => item.Id).Take(limit + 1).ToListAsync(ct);
        var due = routines.Where(item => item.Schedule.OccursOn(day)).ToArray();
        var current = await db.Set<Domain.Family.Family>().AsNoTracking().Where(item => item.Id == family)
            .SelectMany(item => item.Members).Select(member => member.Id).ToListAsync(ct);
        foreach (var routine in due)
        {
            Guid[]? targets = null;
            if (routine.Scope == RoutineScope.Members)
            {
                targets = routine.TargetMemberIds.Where(current.Contains).Select(id => id.Value).ToArray();
                if (targets.Length == 0 || people.Count > 0 && !targets.Any(people.Contains)) continue;
            }
            rows.Add(new(routine.Id.Value, "Rutina", routine.Name.Value, day, routine.Schedule.Time,
                EndTime: routine.Schedule.EndTime, People: targets));
        }

        return routines.Count > limit;
    }
}
