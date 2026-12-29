import type { ShortMonthAnswer } from "../../components/ShortMonthQuestion";
// Shared utilities for the Lists surface.

export const WEEK_DAYS = ["Su", "Mo", "Tu", "We", "Th", "Fr", "Sa"] as const;

/** Converts an ISO datetime string to "YYYY-MM-DDTHH:MM" for <input type="datetime-local">. */
export function toLocalInput(iso: string | null): string {
  if (!iso) return "";
  try {
    const d = new Date(iso);
    const pad = (n: number) => String(n).padStart(2, "0");
    return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
  } catch {
    return "";
  }
}

/** Converts a "YYYY-MM-DDTHH:MM" local string back to ISO, or null if empty. */
export function fromLocalInput(localStr: string): string | null {
  if (!localStr) return null;
  try {
    return new Date(localStr).toISOString();
  } catch {
    return null;
  }
}

/** Formats an item's optional update timestamp for the inspector. */
export function formatListItemUpdatedDate(updatedAtUtc?: string | null): string | null {
  if (!updatedAtUtc) return null;
  const date = new Date(updatedAtUtc);
  if (Number.isNaN(date.getTime())) return null;
  return date.toLocaleDateString(undefined, { month: "short", day: "numeric" });
}

// Canonical repeat format: "Daily" | "Weekly:1,3,5" | "Monthly" | "Yearly"
// "Monthly" and "Yearly" can end in ":last" or ":skip", the answer about a day that does not come every time.
// Days of week: 0=Sun, 1=Mon … 6=Sat

export function parseRepeat(val: string | null): { freq: string; days: number[]; answer: ShortMonthAnswer | null } {
  if (!val) return { freq: "", days: [], answer: null };
  const [freq, daysPart] = val.split(":");
  const days = daysPart
    ? daysPart.split(",").map(Number).filter((d) => d >= 0 && d <= 6)
    : [];
  return { freq, days, answer: daysPart === "last" || daysPart === "skip" ? daysPart : null };
}

/** The day of the month that a repeat keeps and that does not come every time, or null when it always comes. */
export function uncertainDay(freq: string, startsOn: string): number | null {
  const [, month, day] = startsOn.split("-").map(Number);
  if (freq === "Monthly") return day > 28 ? day : null;
  return freq === "Yearly" && month === 2 && day === 29 ? day : null;
}

export function serializeRepeat(freq: string, days: number[], answer: ShortMonthAnswer | null = null): string | null {
  if (!freq) return null;
  if (freq === "Weekly" && days.length > 0) {
    return `Weekly:${[...days].sort((a, b) => a - b).join(",")}`;
  }
  return answer && (freq === "Monthly" || freq === "Yearly") ? `${freq}:${answer}` : freq;
}
