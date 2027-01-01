using System.Text.Json;
using DomusMind.Contracts.Tasks;
using DomusMind.Domain.Family;
using DomusMind.Domain.Shared;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using DomusMind.Domain.Tasks.ValueObjects;

namespace DomusMind.Modules.Tasks.Persistence;

/// <summary>Stores the past periods of a routine as JSON. They are only read and written with their routine.</summary>
internal static class RoutinePeriodJson
{
    private sealed record Row(DateOnly From, DateOnly Until, string Name, string Scope, string Color, string Frequency,
        DayOfWeek[] DaysOfWeek, int[] DaysOfMonth, int? MonthOfYear, bool LastDayOfMonth, TimeOnly? Time, TimeOnly? EndTime, Guid[] People, DateOnly? EndDate, RoutineReminder? Reminder);

    public static string Write(IReadOnlyList<RoutinePeriod> periods) => JsonSerializer.Serialize(periods.Select(period => new Row(
        period.From, period.Until, period.Name.Value, period.Scope.ToString(), period.Color.Value, period.Schedule.Frequency.ToString(),
        [.. period.Schedule.DaysOfWeek], [.. period.Schedule.DaysOfMonth], period.Schedule.MonthOfYear, period.Schedule.LastDayOfMonth,
        period.Schedule.Time, period.Schedule.EndTime, [.. period.TargetMemberIds.Select(member => member.Value)], period.Schedule.EndDate, period.Schedule.Reminder)));

    public static IReadOnlyList<RoutinePeriod> Read(string json) => [.. JsonSerializer.Deserialize<Row[]>(json)!.Select(row => new RoutinePeriod(
        row.From, row.Until, RoutineName.Create(row.Name), Enum.Parse<RoutineScope>(row.Scope), HexColor.From(row.Color), Schedule(row),
        [.. row.People.Select(MemberId.From)]))];

    private static RoutineSchedule Schedule(Row row) => RoutineSchedule.Restore(Enum.Parse<RoutineFrequency>(row.Frequency),
        row.DaysOfWeek, row.DaysOfMonth, row.MonthOfYear, row.LastDayOfMonth, row.Time, row.EndTime).WithEndDate(row.EndDate).WithReminder(row.Reminder);
}
