import type { RoutineReminder } from "../../api/types/calendarTypes";

export function validReminder(reminder: RoutineReminder, start: string): boolean {
  if (reminder.minutesBefore != null) {
    return !!start && Number.isInteger(reminder.minutesBefore) && reminder.minutesBefore > 0;
  }
  return !!reminder.at && (Boolean(reminder.previousDay) || !start || reminder.at < start);
}
