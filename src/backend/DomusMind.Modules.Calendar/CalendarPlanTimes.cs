using DomusMind.Modules.Calendar.Contracts;

namespace DomusMind.Modules.Calendar;

internal sealed class CalendarPlanTimes : ICalendarPlanTimes
{
    public bool IsValid(string? date, string? time, string? endDate, string? endTime)
    {
        try
        {
            _ = CalendarTime.ParseEventTime(date!, time, endDate!, endTime);
            return true;
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException or InvalidOperationException)
        {
            return false;
        }
    }
}
