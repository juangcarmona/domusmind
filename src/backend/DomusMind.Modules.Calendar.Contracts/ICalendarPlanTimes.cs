namespace DomusMind.Modules.Calendar.Contracts;

/// <summary>Validates Plan times with the same rules Calendar applies when it schedules or reschedules a Plan.</summary>
public interface ICalendarPlanTimes
{
    bool IsValid(string? date, string? time, string? endDate, string? endTime);
}
