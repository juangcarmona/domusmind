import type { RoutineReminder } from "../../api/types/calendarTypes";

// HTML time inputs may omit zero seconds. API values include them.
function clockValue(time: string): string {
  const [whole, fraction = ""] = time.split(".");
  return (whole.length === 5 ? whole + ":00" : whole) + fraction.padEnd(7, "0");
}

export function validReminder(reminder: RoutineReminder, start: string): boolean {
  if (reminder.minutesBefore != null) {
    return !!start && Number.isInteger(reminder.minutesBefore) && reminder.minutesBefore > 0;
  }
  return !!reminder.at && (Boolean(reminder.previousDay) || !start || clockValue(reminder.at) < clockValue(start));
}

export function reminderForSave(value: RoutineReminder | null, inQuietHours: boolean) {
  if (!value?.atItsOwnTime || inQuietHours) return value;
  return { ...value, atItsOwnTime: false, ownTimeDate: null };
}
