using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.MealPlanning.GetMealPlansForAgenda;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using Microsoft.EntityFrameworkCore;
using MealType = DomusMind.Domain.MealPlanning.Enums.MealType;

namespace DomusMind.Application.Features.Chats.Telegram;

// These entries are shown as household entries in the Agenda. Member-scoped
// routines, personal feeds and meal plans that do not affect the whole household
// have no path into this group projection.
internal static class SharedHouseholdAgendaProjection
{
    internal static async Task<bool> AddDayAsync(IDomusMindDbContext db, FamilyId family, DateOnly day,
        ICollection<TelegramReadRow> rows, int limit, CancellationToken ct)
    {
        var routines = await db.Set<Routine>().AsNoTracking()
            .Where(item => item.FamilyId == family && item.Scope == RoutineScope.Household && item.Status == RoutineStatus.Active)
            .OrderBy(item => item.Id).Take(limit + 1).ToListAsync(ct);
        foreach (var item in routines.Where(item => item.Schedule.OccursOn(day)))
            rows.Add(new(item.Id.Value, "Rutina", item.Name.Value, day, item.Schedule.Time,
                EndTime: item.Schedule.EndTime));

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
        var meals = await MealPlansForAgendaProjection.ReadAsync(db, family, weekStart, ct, wholeHouseholdOnly: true);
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
        return routines.Count > limit || notes.Count > limit;
    }
}
