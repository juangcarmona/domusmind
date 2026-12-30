export const DAY_ORDER = [
  "sunday",
  "monday",
  "tuesday",
  "wednesday",
  "thursday",
  "friday",
  "saturday",
];

export function startOfWeek(d: Date, firstDayOfWeek?: string | null): Date {
  const targetDay = DAY_ORDER.indexOf((firstDayOfWeek ?? "monday").toLowerCase());
  const safeTarget = targetDay < 0 ? 1 : targetDay;
  const day = d.getDay();
  let diff = day - safeTarget;
  if (diff < 0) diff += 7;
  return new Date(d.getFullYear(), d.getMonth(), d.getDate() - diff);
}

export function toIsoDate(d: Date): string {
  const y = d.getFullYear();
  const m = String(d.getMonth() + 1).padStart(2, "0");
  const day = String(d.getDate()).padStart(2, "0");
  return `${y}-${m}-${day}`;
}

export function addDays(iso: string, n: number): string {
  const d = new Date(iso + "T00:00:00");
  d.setDate(d.getDate() + n);
  return toIsoDate(d);
}

export function addMonths(iso: string, n: number): string {
  const [year, month, day] = iso.split("-").map(Number);
  // A shorter month has no day 31: its last day is used, so that no month is skipped.
  const lastDay = new Date(year, month + n, 0).getDate();
  return toIsoDate(new Date(year, month - 1 + n, Math.min(day, lastDay)));
}

/** A day as a person says it, for example "Wednesday, January 13". */
export function dayLabel(iso: string, language: string): string {
  return new Date(iso.slice(0, 10) + "T00:00:00").toLocaleDateString(language, { weekday: "long", day: "numeric", month: "long" });
}
